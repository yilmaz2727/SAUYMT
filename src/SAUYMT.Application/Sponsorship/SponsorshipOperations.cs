using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Application.Integration;
using SAUYMT.Application.Competitions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.Application.Sponsorship;

public interface IEventSponsorshipSync
{
    Task EventChangedAsync(ClubEvent entity,DateTimeOffset previousStart,DateTimeOffset previousEnd,EventStatus previousStatus,CancellationToken ct);
    Task ValidateChecklistAsync(Guid eventId,ChecklistStatus proposed,CancellationToken ct);
    Task PushChangesAsync(CancellationToken ct);
}

public sealed partial class SponsorshipOperations(IClubDbContext db,IClubAccess access,SponsorshipAccess permissions,TimeProvider clock,INotificationPush push,IPhase3SourceAccess? sourceAccess=null,IPhase3WorkflowHooks? phase3Hooks=null) : IEventSponsorshipSync
{
    private readonly HashSet<Guid> recipients=[];
    public Task PushChangesAsync(CancellationToken ct)=>PushAsync(ct);
    private static string Text(string? value)=>value?.Trim()??"";
    private static void Validate(object input)=>Validator.ValidateObject(input,new ValidationContext(input),true);
    private static DateTimeOffset? Utc(DateTime? value)=>value.HasValue?ClubTime.ToUtc(value.Value):null;
    private static void WebUrl(string? value) { if(!string.IsNullOrWhiteSpace(value) && (!Uri.TryCreate(value,UriKind.Absolute,out var uri) || uri.Scheme is not "http" and not "https")) throw new BusinessRuleException("Yalnızca HTTP/HTTPS bağlantıları kullanılabilir."); }
    private static string Unit(SupportKind kind,string unit,string currency)
    { SponsorshipRules.Currency(currency); if(!Enum.IsDefined(kind))throw new BusinessRuleException("Destek türü geçersiz."); var value=kind==SupportKind.Cash?currency:Text(unit).ToLowerInvariant(); if(value.Length is 0 or >40)throw new BusinessRuleException("Destek birimi gereklidir (en fazla 40 karakter)."); return value; }
    private async Task NotifyAsync(IEnumerable<Guid> users,string title,string link,string key,CancellationToken ct)
    {
        foreach(var user in users.Distinct())
        {
            if(await db.Notifications.AnyAsync(x=>x.UserId==user&&x.DeduplicationKey==key,ct))continue;
            db.Notifications.Add(new(){UserId=user,Title=title.Length>240?title[..240]:title,Link=link,DeduplicationKey=key}); recipients.Add(user);
        }
    }
    private Task<List<Guid>> TeamAsync(Guid committee,Guid term,CancellationToken ct)=>db.Memberships.Where(x=>x.CommitteeId==committee&&x.TermId==term&&x.User.IsActive).Select(x=>x.UserId).ToListAsync(ct);
    private async Task SaveAsync(CancellationToken ct) { await db.SaveChangesAsync(ct); await PushAsync(ct); }
    private async Task PushAsync(CancellationToken ct) { foreach(var user in recipients) await push.SendAsync(user,ct); recipients.Clear(); }
    private Task<Guid> RoutingAsync(CancellationToken ct)=>db.Committees.Where(x=>x.IsSponsorship&&x.IsActive).Select(x=>x.Id).SingleOrDefaultAsync(ct);
    private async Task FlagRequestOpportunitiesAsync(Guid requestId,CancellationToken ct)
    {foreach(var op in await db.SponsorshipOpportunities.Where(x=>x.Requests.Any(r=>r.RequestId==requestId)).ToListAsync(ct))op.NeedsReview=true;}

    public async Task<Guid> SaveCompanyAsync(CompanyInput input,CancellationToken ct=default)
    {
        Validate(input); await permissions.RequireAreaAsync(true,ct); WebUrl(input.Website);WebUrl(input.LinkedIn);
        var normalized=Text(input.Name).Normalize(NormalizationForm.FormKC).ToUpperInvariant();
        normalized=string.Join(' ',normalized.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
        if(await db.Companies.AnyAsync(x=>x.NormalizedName==normalized&&x.Id!=input.Id,ct)) throw new BusinessRuleException("Bu firma zaten kayıtlı. Pasif kayıtları ve benzer firma adlarını kontrol edin.");
        var entity=input.Id==Guid.Empty?new Company():await db.Companies.Include(x=>x.Assignments).SingleAsync(x=>x.Id==input.Id,ct);
        if(input.Id!=Guid.Empty)ClubOperations.MatchVersion(entity,input.Version);
        foreach(var user in input.UserIds.Distinct())
            if(!await db.Memberships.AnyAsync(x=>x.UserId==user&&x.User.IsActive&&x.Committee.IsSponsorship&&!x.Term.IsArchived,ct))throw new BusinessRuleException("Firma sorumlusu aktif bir sponsorluk üyesi olmalıdır.");
        entity.Name=Text(input.Name);entity.NormalizedName=normalized;entity.Sector=Text(input.Sector);entity.Website=input.Website;entity.Email=input.Email;entity.Phone=input.Phone;entity.LinkedIn=input.LinkedIn;entity.City=Text(input.City);entity.Address=Text(input.Address);entity.Description=Text(input.Description);entity.PotentialSupport=Text(input.PotentialSupport);entity.Notes=Text(input.Notes);entity.IsActive=input.IsActive;
        foreach(var removed in entity.Assignments.Where(x=>!input.UserIds.Contains(x.UserId)).ToArray())db.CompanyAssignments.Remove(removed);
        foreach(var user in input.UserIds.Distinct().Except(entity.Assignments.Select(x=>x.UserId))) { var assignment=new CompanyAssignment{CompanyId=entity.Id,UserId=user};db.CompanyAssignments.Add(assignment); }
        if(input.Id==Guid.Empty)db.Companies.Add(entity);
        await SaveAsync(ct);return entity.Id;
    }
    public async Task<Guid> SaveContactAsync(ContactInput input,CancellationToken ct=default)
    {
        Validate(input);await permissions.RequireAreaAsync(true,ct);WebUrl(input.LinkedIn);
        var company=await db.Companies.SingleAsync(x=>x.Id==input.CompanyId,ct);if(!company.IsActive)throw new BusinessRuleException("Pasif firma değiştirilemez.");
        var entity=input.Id==Guid.Empty?new CompanyContact{CompanyId=input.CompanyId}:await db.CompanyContacts.SingleAsync(x=>x.Id==input.Id&&x.CompanyId==input.CompanyId,ct);
        if(input.Id!=Guid.Empty)ClubOperations.MatchVersion(entity,input.Version);
        if(input.IsPrimary&&input.IsActive&&await db.CompanyContacts.AnyAsync(x=>x.CompanyId==input.CompanyId&&x.Id!=entity.Id&&x.IsPrimary&&x.IsActive,ct))throw new BusinessRuleException("Önce mevcut birincil kişinin birincil işaretini kaldırın.");
        entity.Name=Text(input.Name);entity.Department=Text(input.Department);entity.Position=Text(input.Position);entity.Email=input.Email;entity.Phone=input.Phone;entity.LinkedIn=input.LinkedIn;entity.PreferredMethod=input.PreferredMethod;entity.IsPrimary=input.IsPrimary;entity.IsActive=input.IsActive;entity.Notes=Text(input.Notes);
        if(input.Id==Guid.Empty)db.CompanyContacts.Add(entity);company.UpdatedAt=clock.GetUtcNow();await SaveAsync(ct);return entity.Id;
    }
    public async Task EventChangedAsync(ClubEvent entity,DateTimeOffset previousStart,DateTimeOffset previousEnd,EventStatus previousStatus,CancellationToken ct)
    {
        if(entity.StartsAt==previousStart&&entity.EndsAt==previousEnd&&entity.Status==previousStatus&&!entity.IsArchived)return;
        var requests=await db.SponsorshipRequests.Where(x=>x.EventId==entity.Id&&x.Status!=RequestStatus.Cancelled).ToListAsync(ct);
        if(requests.Count==0)return;
        foreach(var request in requests)request.NeedsReview=true;
        var opportunities=await db.SponsorshipOpportunities.Where(x=>x.Events.Any(e=>e.EventId==entity.Id)||x.Requests.Any(r=>r.Request.EventId==entity.Id)).ToListAsync(ct);
        foreach(var opportunity in opportunities)opportunity.NeedsReview=true;
        await NotifyAsync(await TeamAsync(requests[0].CommitteeId,entity.TermId,ct),"Etkinlik değişti; sponsorlukları inceleyin: "+entity.Title,"/Events/Details/"+entity.Id,$"event-sponsor:{entity.Id}:{entity.Version}",ct);
    }
    public async Task ValidateChecklistAsync(Guid eventId,ChecklistStatus proposed,CancellationToken ct)
    {
        var requests=await db.SponsorshipRequests.Where(x=>x.EventId==eventId&&x.Status!=RequestStatus.Cancelled).ToListAsync(ct);
        if(requests.Count==0)return;
        var expected=ExpectedChecklist(requests);
        if(proposed!=expected)throw new BusinessRuleException("Sponsor kontrol maddesi bağlı zorunlu taleplerden otomatik hesaplanır.");
    }
    private static ChecklistStatus ExpectedChecklist(List<SponsorshipRequest> requests)
    {
        var required=requests.Where(x=>x.IsRequired&&x.Status!=RequestStatus.Cancelled).ToArray();
        return required.Length==0?ChecklistStatus.NotApplicable:required.All(x=>x.Status==RequestStatus.Fulfilled)?ChecklistStatus.Completed:ChecklistStatus.Pending;
    }
    private async Task SyncEventAsync(Guid eventId,CancellationToken ct)
    {
        var parent=await db.Events.SingleAsync(x=>x.Id==eventId,ct);
        var requests=await db.SponsorshipRequests.Where(x=>x.EventId==eventId&&x.Status!=RequestStatus.Cancelled).ToListAsync(ct);
        var item=await db.ChecklistItems.FirstOrDefaultAsync(x=>x.EventId==eventId&&x.IsSponsorship,ct);
        if(item==null){item=new(){EventId=eventId,Title="Sponsor bulundu",IsSponsorship=true};db.ChecklistItems.Add(item);}
        item.Status=ExpectedChecklist(requests);item.CompletedAt=item.Status==ChecklistStatus.Completed?item.CompletedAt??clock.GetUtcNow():null;
        parent.UpdatedAt=clock.GetUtcNow();if(parent.Status==EventStatus.Ready&&item.Status==ChecklistStatus.Pending)parent.Status=EventStatus.Preparing;
    }
    private async Task SyncRequestSourceAsync(SponsorshipRequest request,CancellationToken ct)
    {
        if(request.EventId is {} eventId)await SyncEventAsync(eventId,ct);
        else if(request.CompetitionTeamId is {} teamId && phase3Hooks!=null)
        {
            var competitionId=await ((ICompetitionDbContext)db).CompetitionTeams.Where(x=>x.Id==teamId).Select(x=>x.CompetitionId).SingleAsync(ct);
            await phase3Hooks.CompetitionChangedAsync(competitionId,teamId,ct);
        }
    }
    private async Task<Phase3SourceScope> RequireRequestSourceAsync(Guid? eventId,Guid? teamId,bool manage,CancellationToken ct)
    {
        if(new[]{eventId,teamId}.Count(x=>x.HasValue)!=1)throw new BusinessRuleException("Tek bir etkinlik veya yarışma takımı kaynağı seçin.");
        if(eventId is {} id)
        {
            var parent=await db.Events.SingleAsync(x=>x.Id==id,ct);
            await access.RequireAsync(parent.CommitteeId,parent.TermId,manage,ct);
            if(manage&&(parent.IsArchived||parent.Status is EventStatus.Cancelled or EventStatus.Completed))throw new BusinessRuleException("Kapalı etkinlikte sponsorluk ihtiyacı düzenlenemez.");
            return new(parent.CommitteeId,parent.TermId,parent.Title);
        }
        if(sourceAccess==null)throw new AccessDeniedException();
        return await sourceAccess.RequireAsync(new(CompetitionTeamId:teamId),manage,ct);
    }
    private async Task SyncRequestsAsync(Guid agreementId,CancellationToken ct)
    {
        var requestIds=await db.SponsorshipAgreementAllocations.Where(x=>x.Item.AgreementId==agreementId).Select(x=>x.RequestItem.RequestId).Distinct().ToListAsync(ct);
        foreach(var id in requestIds)
        {
            var request=await db.SponsorshipRequests.Include(x=>x.Items).SingleAsync(x=>x.Id==id,ct);if(request.Status==RequestStatus.Cancelled)continue;
            var sums=await db.SponsorshipAgreementAllocations.Where(x=>x.RequestItem.RequestId==id&&x.Item.Agreement.Status!=AgreementStatus.PendingApproval&&x.Item.Agreement.Status!=AgreementStatus.Cancelled).GroupBy(x=>x.RequestItemId).Select(g=>new{Id=g.Key,Value=g.Sum(x=>x.Value)}).ToListAsync(ct);
            var full=request.Items.All(i=>sums.Any(s=>s.Id==i.Id&&s.Value>=i.Target));
            request.Status=full?RequestStatus.Fulfilled:sums.Any(x=>x.Value>0)?RequestStatus.Partial:RequestStatus.Negotiating;
            await SyncRequestSourceAsync(request,ct);
            var responsible=request.EventId is {} eventId
                ? await db.Events.Where(x=>x.Id==eventId).Select(x=>x.ResponsibleId).SingleAsync(ct)
                : await ((ICompetitionDbContext)db).CompetitionTeams.Where(x=>x.Id==request.CompetitionTeamId).Select(x=>x.CaptainId).SingleAsync(ct);
            await NotifyAsync([responsible],"Sponsorluk talebi güncellendi: "+request.Title,"/Sponsorship/Request/"+request.Id,$"request-result:{id}:{request.Version}:{agreementId}",ct);
        }
    }
}
