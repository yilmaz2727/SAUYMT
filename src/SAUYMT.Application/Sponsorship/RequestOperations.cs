using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.Application.Sponsorship;

public sealed partial class SponsorshipOperations
{
    public async Task<Guid> SaveRequestAsync(RequestInput input,CancellationToken ct=default)
    {
        Validate(input);
        var source=await RequireRequestSourceAsync(input.EventId,input.CompetitionTeamId,true,ct);await permissions.OpenAsync(source.TermId,ct);
        if(input.OperationKey==Guid.Empty)throw new BusinessRuleException("İşlem anahtarı gereklidir.");
        var existing=await db.SponsorshipRequests.FirstOrDefaultAsync(x=>x.EventId==input.EventId&&x.CompetitionTeamId==input.CompetitionTeamId&&x.OperationKey==input.OperationKey,ct);
        if(input.Id==Guid.Empty&&existing!=null)return existing.Id;
        await using var tx=await db.BeginTransactionAsync(ct);
        try
        {
            var committee=await RoutingAsync(ct);if(committee==Guid.Empty)throw new BusinessRuleException("Yönetimden bir komiteyi sponsorluk birimi olarak seçmesini isteyin.");
            var entity=input.Id==Guid.Empty?new SponsorshipRequest{EventId=input.EventId,CompetitionTeamId=input.CompetitionTeamId,TermId=source.TermId,SourceCommitteeId=source.CommitteeId,CommitteeId=committee,OperationKey=input.OperationKey}:await db.SponsorshipRequests.SingleAsync(x=>x.Id==input.Id&&x.EventId==input.EventId&&x.CompetitionTeamId==input.CompetitionTeamId,ct);
            if(input.Id!=Guid.Empty)ClubOperations.MatchVersion(entity,input.Version);
            entity.Title=Text(input.Title);entity.Description=Text(input.Description);entity.Benefits=Text(input.Benefits);entity.DueAt=ClubTime.ToUtc(input.DueAt);entity.Priority=input.Priority;entity.IsRequired=input.IsRequired;
            if(input.Id==Guid.Empty)
            {
                SponsorshipRules.Positive(input.Target);var unit=Unit(input.Kind,input.Unit,input.Currency);
                entity.Items.Add(new(){Kind=input.Kind,Description=entity.Title,Target=input.Target,Unit=unit,Currency=input.Currency});db.SponsorshipRequests.Add(entity);
            }
            else {entity.NeedsReview=true;await FlagRequestOpportunitiesAsync(entity.Id,ct);}
            if(input.EventId is {} eventId)(await db.Events.SingleAsync(x=>x.Id==eventId,ct)).UpdatedAt=clock.GetUtcNow();
            await NotifyAsync(await TeamAsync(committee,source.TermId,ct),"Sponsorluk talebi: "+entity.Title,"/Sponsorship/Request/"+entity.Id,$"request:{entity.Id}:{(input.Id==Guid.Empty?input.OperationKey:entity.Version)}",ct);
            await db.SaveChangesAsync(ct);await SyncRequestSourceAsync(entity,ct);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);await PushAsync(ct);return entity.Id;
        }
        catch(DbUpdateException) when(input.Id==Guid.Empty)
        {
            await tx.RollbackAsync(ct);db.ClearTracking();recipients.Clear();
            var duplicate=await db.SponsorshipRequests.FirstOrDefaultAsync(x=>x.EventId==input.EventId&&x.CompetitionTeamId==input.CompetitionTeamId&&x.OperationKey==input.OperationKey,ct);
            if(duplicate!=null)return duplicate.Id;throw;
        }
    }
    public async Task SaveRequestItemAsync(RequestItemInput input,CancellationToken ct=default)
    {
        Validate(input);SponsorshipRules.Positive(input.Target);var unit=Unit(input.Kind,input.Unit,input.Currency);
        var request=await db.SponsorshipRequests.Include(x=>x.Event).SingleAsync(x=>x.Id==input.RequestId,ct);
        await RequireRequestSourceAsync(request.EventId,request.CompetitionTeamId,true,ct);await permissions.OpenAsync(request.TermId,ct);
        if(request.Status==RequestStatus.Cancelled)throw new BusinessRuleException("Kapalı talep değiştirilemez.");
        var item=input.Id==Guid.Empty?new SponsorshipRequestItem{RequestId=request.Id}:await db.SponsorshipRequestItems.SingleAsync(x=>x.Id==input.Id&&x.RequestId==request.Id,ct);
        if(input.Id!=Guid.Empty)
        {
            ClubOperations.MatchVersion(item,input.Version);
            if(await db.SponsorshipAgreementAllocations.AnyAsync(x=>x.RequestItemId==item.Id,ct))throw new BusinessRuleException("Dağıtılmış ihtiyaç kalemi değiştirilemez. Yeni ihtiyaç oluşturun ve mevcut anlaşmayı inceleyin.");
        }
        item.Kind=input.Kind;item.Description=Text(input.Description);item.Target=input.Target;item.Unit=unit;item.Currency=input.Currency;
        if(input.Id==Guid.Empty)db.SponsorshipRequestItems.Add(item);
        request.NeedsReview=true;request.Status=RequestStatus.Reviewing;request.UpdatedAt=clock.GetUtcNow();
        await FlagRequestOpportunitiesAsync(request.Id,ct);
        await using var tx=await db.BeginTransactionAsync(ct);await db.SaveChangesAsync(ct);await SyncRequestSourceAsync(request,ct);
        await NotifyAsync(await TeamAsync(request.CommitteeId,request.TermId,ct),"Sponsorluk ihtiyacı değişti: "+request.Title,"/Sponsorship/Request/"+request.Id,$"need:{request.Id}:{request.Version}",ct);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);await PushAsync(ct);
    }
    public async Task AssignRequestAsync(Guid id,Guid version,List<Guid> users,RequestStatus status,CancellationToken ct=default)
    {
        var request=await permissions.RequestAsync(id,true,ct);ClubOperations.MatchVersion(request,version);
        if(status is RequestStatus.Partial or RequestStatus.Fulfilled || !Enum.IsDefined(status))throw new BusinessRuleException("Karşılanma durumu onaylı anlaşmalardan hesaplanır.");
        if(request.Status is RequestStatus.Fulfilled or RequestStatus.Partial && status!=RequestStatus.Cancelled)status=request.Status;
        var unique=users.Distinct().ToArray();foreach(var user in unique)await permissions.MemberAsync(user,request.CommitteeId,request.TermId,ct);
        foreach(var removed in request.Assignments.Where(x=>!unique.Contains(x.UserId)).ToArray())db.SponsorshipRequestAssignments.Remove(removed);
        foreach(var user in unique.Except(request.Assignments.Select(x=>x.UserId)))
        {
            db.SponsorshipRequestAssignments.Add(new(){RequestId=id,UserId=user});
            await NotifyAsync([user],"Sponsorluk sorumluluğu: "+request.Title,"/Sponsorship/Request/"+id,$"request-assignment:{id}:{user}:{request.Version}",ct);
        }
        request.Status=status;request.NeedsReview=false;request.UpdatedAt=clock.GetUtcNow();
        await using var tx=await db.BeginTransactionAsync(ct);await db.SaveChangesAsync(ct);await SyncRequestSourceAsync(request,ct);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);await PushAsync(ct);
    }
}
