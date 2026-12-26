using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.Application.Sponsorship;

public sealed partial class SponsorshipOperations
{
    public async Task AcknowledgeOpportunityAsync(Guid id,Guid version,string? explanation,CancellationToken ct=default)
    {
        var entity=await permissions.OpportunityAsync(id,true,ct);await permissions.RequireScopeAsync(entity.CommitteeId,entity.TermId,true,ct);ClubOperations.MatchVersion(entity,version);
        if(string.IsNullOrWhiteSpace(explanation)||explanation.Length>3800)throw new BusinessRuleException("İnceleme açıklaması gereklidir (en fazla 3800 karakter).");
        entity.NeedsReview=false;db.SponsorshipStatusHistories.Add(new(){OpportunityId=id,ActorId=access.UserId,Previous=entity.Status,Current=entity.Status,Explanation="Değişiklik incelemesi: "+explanation});await SaveAsync(ct);
    }
    public async Task<Guid> SaveOpportunityAsync(OpportunityInput input,CancellationToken ct=default)
    {
        Validate(input);SponsorshipRules.Currency(input.Currency);
        foreach(var value in new[]{input.RequestedCash,input.OfferedCash})if(value!=0)SponsorshipRules.Positive(value);
        SponsorshipOpportunity entity;
        var creating=input.Id==Guid.Empty;
        if(creating)
        {
            var committee=await RoutingAsync(ct);await permissions.RequireScopeAsync(committee,input.TermId,false,ct);await permissions.OpenAsync(input.TermId,ct);
            var manage=await access.CanAccessAsync(committee,input.TermId,true,ct);
            if(!manage)
            {
                if(input.RequestIds.Count==0||input.UserIds.Distinct().Any(x=>x!=access.UserId))throw new AccessDeniedException();
                foreach(var id in input.RequestIds)
                    if(!await db.SponsorshipRequests.AnyAsync(x=>x.Id==id&&x.TermId==input.TermId&&x.CommitteeId==committee&&x.Assignments.Any(a=>a.UserId==access.UserId),ct))throw new AccessDeniedException();
                input.UserIds=[access.UserId];
            }
            entity=new(){CompanyId=input.CompanyId,TermId=input.TermId,CommitteeId=committee};
        }
        else
        {
            entity=await permissions.OpportunityAsync(input.Id,true,ct);ClubOperations.MatchVersion(entity,input.Version);
            if(entity.CompanyId!=input.CompanyId||entity.TermId!=input.TermId)throw new BusinessRuleException("Firma ve dönem değiştirilemez.");
            if(entity.Status is OpportunityStatus.Won or OpportunityStatus.Lost or OpportunityStatus.Closed)throw new BusinessRuleException("Sonuçlanan görüşmenin geçmişi değiştirilemez.");
            var changeAssignments=!entity.Assignments.Select(x=>x.UserId).Order().SequenceEqual(input.UserIds.Distinct().Order());
            if(changeAssignments)await permissions.RequireScopeAsync(entity.CommitteeId,entity.TermId,true,ct);
            if(!entity.Events.Select(x=>x.EventId).Order().SequenceEqual(input.EventIds.Distinct().Order())||!entity.Requests.Select(x=>x.RequestId).Order().SequenceEqual(input.RequestIds.Distinct().Order()))throw new BusinessRuleException("Görüşmenin kaynak bağlantıları değiştirilemez; ayrı görüşme oluşturun.");
        }
        if(!await db.Companies.AnyAsync(x=>x.Id==entity.CompanyId&&x.IsActive,ct))throw new BusinessRuleException("Aktif bir firma seçin.");
        if(input.ContactId.HasValue&&!await db.CompanyContacts.AnyAsync(x=>x.Id==input.ContactId&&x.CompanyId==entity.CompanyId&&x.IsActive,ct))throw new BusinessRuleException("İletişim kişisi seçilen firmaya ait olmalıdır.");
        var users=input.UserIds.Distinct().ToArray();if(users.Length==0)throw new BusinessRuleException("En az bir sorumlu seçin.");
        foreach(var user in users)await permissions.MemberAsync(user,entity.CommitteeId,entity.TermId,ct);
        if(creating)
        {
            var events=input.EventIds.Distinct().ToHashSet();
            foreach(var requestId in input.RequestIds.Distinct())
            {
                var request=await db.SponsorshipRequests.SingleAsync(x=>x.Id==requestId,ct);
                if(request.TermId!=entity.TermId||request.CommitteeId!=entity.CommitteeId||request.Status==RequestStatus.Cancelled)throw new BusinessRuleException("Talep görüşmeyle aynı açık dönem ve sponsorluk birimine ait olmalıdır.");
                entity.Requests.Add(new(){RequestId=requestId});if(request.EventId is {} sourceEventId)events.Add(sourceEventId);
            }
            foreach(var eventId in events)
            {
                if(!await db.Events.AnyAsync(x=>x.Id==eventId&&x.TermId==entity.TermId&&!x.IsArchived&&x.Status!=Domain.Events.EventStatus.Cancelled,ct))throw new BusinessRuleException("Etkinlik aynı dönemde ve açık olmalıdır.");
                var source=await db.Events.SingleAsync(x=>x.Id==eventId,ct);
                if(!entity.Requests.Any()&&!await access.CanAccessAsync(source.CommitteeId,source.TermId,false,ct)||!await db.SponsorshipRequests.AnyAsync(x=>input.RequestIds.Contains(x.Id)&&x.EventId==eventId,ct)&&!await access.CanAccessAsync(source.CommitteeId,source.TermId,false,ct))throw new AccessDeniedException();
                entity.Events.Add(new(){EventId=eventId});
            }
        }
        entity.Title=Text(input.Title);entity.ContactId=input.ContactId;entity.Kind=input.Kind;entity.Expectations=Text(input.Expectations);entity.Benefits=Text(input.Benefits);entity.RequestedCash=input.RequestedCash;entity.OfferedCash=input.OfferedCash;entity.Currency=input.Currency;entity.RequestedInKind=Text(input.RequestedInKind);entity.OfferedInKind=Text(input.OfferedInKind);entity.AgreedInKind=Text(input.AgreedInKind);entity.NextContactAt=Utc(input.NextContactAt);entity.OfferDueAt=Utc(input.OfferDueAt);entity.ExpectedCloseAt=Utc(input.ExpectedCloseAt);entity.Priority=input.Priority;entity.Notes=Text(input.Notes);entity.UpdatedAt=clock.GetUtcNow();if(input.ReviewAcknowledged)entity.NeedsReview=false;
        foreach(var removed in entity.Assignments.Where(x=>!users.Contains(x.UserId)).ToArray())db.SponsorshipOpportunityAssignments.Remove(removed);
        foreach(var user in users.Except(entity.Assignments.Select(x=>x.UserId)))
        {
            var assignment=new SponsorshipOpportunityAssignment{OpportunityId=entity.Id,UserId=user};
            if(creating)entity.Assignments.Add(assignment);else db.SponsorshipOpportunityAssignments.Add(assignment);
            await NotifyAsync([user],"Yeni sponsorluk görüşmesi: "+entity.Title,"/Sponsorship/Opportunity/"+entity.Id,$"opportunity-assignment:{entity.Id}:{user}:{entity.Version}",ct);
        }
        if(creating)db.SponsorshipOpportunities.Add(entity);
        await SaveAsync(ct);return entity.Id;
    }
    public async Task ChangeOpportunityStatusAsync(Guid id,Guid version,OpportunityStatus status,string? explanation,CancellationToken ct=default)
    {
        var entity=await permissions.OpportunityAsync(id,true,ct);ClubOperations.MatchVersion(entity,version);
        SponsorshipRules.ValidateTransition(entity.Status,status,explanation);
        if(Text(explanation).Length>4000)throw new BusinessRuleException("Açıklama çok uzun.");
        db.SponsorshipStatusHistories.Add(new(){OpportunityId=id,Previous=entity.Status,Current=status,Explanation=Text(explanation),ActorId=access.UserId});
        entity.Status=status;if(status==OpportunityStatus.Lost)entity.LostReason=Text(explanation);
        await NotifyAsync(entity.Assignments.Select(x=>x.UserId),"Görüşme durumu değişti: "+entity.Title,"/Sponsorship/Opportunity/"+id,$"opportunity-status:{id}:{version}",ct);
        await SaveAsync(ct);
    }
    public async Task<Guid> AddInteractionAsync(InteractionInput input,CancellationToken ct=default)
    {
        Validate(input);var entity=await permissions.OpportunityAsync(input.OpportunityId,true,ct);ClubOperations.MatchVersion(entity,input.Version);
        if(input.ContactId.HasValue&&!await db.CompanyContacts.AnyAsync(x=>x.Id==input.ContactId&&x.CompanyId==entity.CompanyId,ct))throw new BusinessRuleException("Kişi firmaya ait olmalıdır.");
        var occurred=ClubTime.ToUtc(input.OccurredAt);if(occurred>clock.GetUtcNow().AddMinutes(5))throw new BusinessRuleException("Gerçekleşmemiş iletişim geçmişe kaydedilemez.");
        var interaction=new SponsorshipInteraction{OpportunityId=entity.Id,ContactId=input.ContactId,ActorId=access.UserId,Method=input.Method,OccurredAt=occurred,Summary=Text(input.Summary),Response=Text(input.Response),Decisions=Text(input.Decisions),NextAction=Text(input.NextAction),NextContactAt=Utc(input.NextContactAt)};
        db.SponsorshipInteractions.Add(interaction);
        if(!entity.LastContactAt.HasValue||occurred>=entity.LastContactAt) {entity.LastContactAt=occurred;entity.NextContactAt=interaction.NextContactAt;}
        if(!entity.Company.LastContactAt.HasValue||occurred>entity.Company.LastContactAt)entity.Company.LastContactAt=occurred;
        entity.UpdatedAt=clock.GetUtcNow();await SaveAsync(ct);return interaction.Id;
    }
}
