using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Application.Integration;

/// <summary>Cross-module consequences share the caller's database transaction and concurrency tokens.</summary>
public sealed class Phase3WorkflowHooks(IMediaDbContext db,ICompetitionDbContext competitions,TimeProvider clock) : IPhase3WorkflowHooks
{
    public static bool Matches(MediaContentType content,MediaChecklistKind kind)=>kind switch
    {
        MediaChecklistKind.PosterApproved=>content==MediaContentType.Poster,
        MediaChecklistKind.CertificatesApproved=>content==MediaContentType.Certificate,
        MediaChecklistKind.AnnouncementPublished=>RequiresPublication(content),
        _=>false
    };
    public static bool RequiresPublication(MediaContentType content)=>content is MediaContentType.InstagramPost or MediaContentType.InstagramStory or MediaContentType.LinkedInPost or MediaContentType.Video or MediaContentType.Announcement or MediaContentType.SponsorPromotion or MediaContentType.AfterEvent;
    public static bool HasApproval(MediaRequest request)=>request.ApprovedVersionId is {} id&&request.Versions.Any(v=>v.Id==id&&v.ReviewStatus==MediaReviewStatus.Approved)&&request.Stage is MediaStage.Approved or MediaStage.Scheduled or MediaStage.Published;
    public static bool HasPublication(MediaRequest request)
    {
        var plans=request.PublishingPlans.Where(x=>x.Status!=PublishingStatus.Cancelled).ToArray();
        return HasApproval(request)&&plans.Length>0&&plans.All(x=>x.MediaContentVersionId==request.ApprovedVersionId&&x.Status==PublishingStatus.Published&&x.PublishedAt.HasValue&&!string.IsNullOrWhiteSpace(x.PublishedUrl));
    }
    public static ChecklistStatus Expected(IEnumerable<MediaRequest> source,MediaChecklistKind kind)
    {
        var required=source.Where(x=>x.IsRequired&&!x.IsArchived&&x.Stage!=MediaStage.Cancelled&&Matches(x.ContentType,kind)).ToArray();
        if(required.Length==0)return ChecklistStatus.NotApplicable;
        return required.All(x=>kind==MediaChecklistKind.AnnouncementPublished?HasPublication(x):HasApproval(x))?ChecklistStatus.Completed:ChecklistStatus.Pending;
    }
    private IQueryable<MediaRequest> Detailed()=>db.MediaRequests.Include(x=>x.Versions).Include(x=>x.PublishingPlans);
    public async Task ValidateEventChecklistAsync(Guid eventId,MediaChecklistKind kind,ChecklistStatus status,CancellationToken ct=default)
    {
        var requests=await Detailed().Where(x=>x.EventId==eventId).ToListAsync(ct);
        if(!requests.Any(x=>Matches(x.ContentType,kind)))return; // Existing manual checklists remain valid until this workflow is used.
        if(status!=Expected(requests,kind))throw new BusinessRuleException("Medya kontrol maddesi zorunlu taleplerin onay veya gerçek yayın durumundan hesaplanır.");
    }
    public async Task MediaChangedAsync(Guid mediaRequestId,CancellationToken ct=default)
    {
        var request=await Detailed().SingleAsync(x=>x.Id==mediaRequestId,ct);
        if(request.EventId is {} eventId)
        {
            var parent=await db.Events.SingleAsync(x=>x.Id==eventId,ct);
            var requests=await Detailed().Where(x=>x.EventId==eventId).ToListAsync(ct);
            foreach(var item in await db.ChecklistItems.Where(x=>x.EventId==eventId&&x.MediaKind!=null).ToListAsync(ct))
            {
                var kind=item.MediaKind!.Value;if(!requests.Any(x=>Matches(x.ContentType,kind)))continue;
                var expected=Expected(requests,kind);item.Status=expected;item.CompletedAt=expected==ChecklistStatus.Completed?item.CompletedAt??clock.GetUtcNow():null;
                if(parent.Status==EventStatus.Ready&&item.IsRequired&&expected==ChecklistStatus.Pending)parent.Status=EventStatus.Preparing;
            }
            parent.UpdatedAt=clock.GetUtcNow();
        }
        if(!(RequiresPublication(request.ContentType)?HasPublication(request):HasApproval(request)))
            foreach(var task in await db.WorkItems.Where(x=>x.MediaRequestId==request.Id&&x.Status==WorkStatus.Completed).ToListAsync(ct))
            {
                db.WorkHistory.Add(new(){WorkItemId=task.Id,Previous=WorkStatus.Completed,Current=WorkStatus.InReview});
                task.Status=WorkStatus.InReview;task.CompletedAt=null;
            }
        if(request.SponsorObligationId is {} obligationId)
        {
            var obligation=await db.SponsorObligations.Include(x=>x.WorkItem).SingleAsync(x=>x.Id==obligationId,ct);
            obligation.UpdatedAt=clock.GetUtcNow();obligation.WorkItem.UpdatedAt=clock.GetUtcNow();
            if(obligation.WorkItem.Status==WorkStatus.Completed&&!await ObligationReadyAsync(obligationId,ct))
            {
                db.WorkHistory.Add(new(){WorkItemId=obligation.WorkItemId,Previous=WorkStatus.Completed,Current=WorkStatus.InReview});
                obligation.WorkItem.Status=WorkStatus.InReview;obligation.WorkItem.CompletedAt=null;
            }
        }
    }
    private async Task<bool> ObligationReadyAsync(Guid obligationId,CancellationToken ct)
    {
        var evidence=await db.SponsorObligations.Where(x=>x.Id==obligationId).Select(x=>x.Evidence).SingleAsync(ct);
        var all=await Detailed().Where(x=>x.SponsorObligationId==obligationId).ToListAsync(ct);
        // Coordinate with concurrent revision/publication transactions; completion cannot race past a new revision.
        foreach(var request in all)request.UpdatedAt=clock.GetUtcNow();
        var active=all.Where(x=>!x.IsArchived&&x.Stage!=MediaStage.Cancelled).ToArray();
        var required=active.Where(x=>x.IsRequired).ToArray();
        if(required.Length==0)required=active;
        return active.Length>0&&!string.IsNullOrWhiteSpace(evidence)&&required.All(x=>RequiresPublication(x.ContentType)?HasPublication(x):HasApproval(x));
    }
    public async Task ValidateWorkCompletionAsync(Guid workItemId,CancellationToken ct=default)
    {
        var obligation=await db.SponsorObligations.FirstOrDefaultAsync(x=>x.WorkItemId==workItemId,ct);
        if(obligation!=null&&await db.MediaRequests.AnyAsync(x=>x.SponsorObligationId==obligation.Id,ct))
        {
            obligation.UpdatedAt=clock.GetUtcNow();
            if(!await ObligationReadyAsync(obligation.Id,ct))throw new BusinessRuleException("Medya yükümlülüğü için gerekli final onayları, gerçek yayın bilgileri ve tamamlanma kanıtı gereklidir.");
        }
        var task=await db.WorkItems.SingleAsync(x=>x.Id==workItemId,ct);
        if(task.MediaRequestId is {} requestId)
        {
            var request=await Detailed().SingleAsync(x=>x.Id==requestId,ct);request.UpdatedAt=clock.GetUtcNow();
            if(!(RequiresPublication(request.ContentType)?HasPublication(request):HasApproval(request)))throw new BusinessRuleException("Medya görevi gerekli final onayı veya gerçek yayın tamamlanmadan kapatılamaz.");
        }
    }
    public async Task CompetitionChangedAsync(Guid competitionId,Guid? teamId,CancellationToken ct=default)
    {
        var competition=await competitions.Competitions.SingleAsync(x=>x.Id==competitionId,ct);
        var teamIds=competitions.CompetitionTeams.Where(x=>x.CompetitionId==competitionId&&(!teamId.HasValue||x.Id==teamId)).Select(x=>x.Id);
        var requests=await db.SponsorshipRequests.Where(x=>x.CompetitionTeamId.HasValue&&teamIds.Contains(x.CompetitionTeamId.Value)&&x.Status!=RequestStatus.Cancelled).ToListAsync(ct);
        foreach(var request in requests)request.NeedsReview=true;
        var requestIds=requests.Select(x=>x.Id).ToArray();
        foreach(var opportunity in await db.SponsorshipOpportunities.Where(x=>x.Requests.Any(r=>requestIds.Contains(r.RequestId))).ToListAsync(ct))opportunity.NeedsReview=true;
    }
}
