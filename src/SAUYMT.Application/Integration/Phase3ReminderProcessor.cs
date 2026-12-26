using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Operations;

namespace SAUYMT.Application.Integration;

public sealed class Phase3ReminderOptions
{
    public bool Enabled {get;set;}=true;
    public int LookAheadHours {get;set;}=24;
}
/// <summary>Only deadlines and publication reminders; task reminders remain owned by the existing processor.</summary>
public sealed class Phase3ReminderProcessor(IMediaDbContext db,ICompetitionDbContext competitions,TimeProvider clock,INotificationPush push,Phase3ReminderOptions options)
{
    public async Task<int> RunAsync(CancellationToken ct=default)
    {
        if(!options.Enabled)return 0;var now=clock.GetUtcNow();var until=now.AddHours(Math.Clamp(options.LookAheadHours,1,168));var count=0;
        var contests=await competitions.Competitions.AsNoTracking().Where(x=>!x.IsArchived&&!x.Term.IsArchived&&x.Committee.IsActive&&x.ApplicationDeadline<until&&x.Status!=CompetitionStatus.Rejected&&x.Status!=CompetitionStatus.Deferred).ToListAsync(ct);
        foreach(var contest in contests)
        {
            var members=await db.Memberships.Where(x=>x.CommitteeId==contest.CommitteeId&&x.TermId==contest.TermId&&x.User.IsActive).Select(x=>x.UserId).ToListAsync(ct);
            var teamMembers=await competitions.CompetitionTeamMembers.Where(x=>x.Team.CompetitionId==contest.Id&&!x.Team.IsArchived&&x.IsActive&&x.User.IsActive).Select(x=>new{x.UserId,x.TeamId}).ToListAsync(ct);
            count+=await NotifyAsync(members,"Yarışma son başvuru tarihi","/Competition/Details/"+contest.Id,"competition:"+contest.Id,contest.ApplicationDeadline!.Value,now,ct);
            foreach(var team in teamMembers.GroupBy(x=>x.TeamId))count+=await NotifyAsync(team.Select(x=>x.UserId).Except(members),"Takımın yarışma başvuru tarihi","/Competition/Team/"+team.Key,"competition:"+contest.Id,contest.ApplicationDeadline.Value,now,ct);
        }
        var requests=await db.MediaRequests.AsNoTracking().Include(x=>x.Assignments).Include(x=>x.PublishingPlans).Where(x=>!x.IsArchived&&!x.Term.IsArchived&&x.Committee.IsActive&&x.Stage!=MediaStage.Published&&x.Stage!=MediaStage.Cancelled).ToListAsync(ct);
        foreach(var request in requests)
        {
            var recipients=await db.Memberships.Where(x=>x.CommitteeId==request.CommitteeId&&x.TermId==request.TermId&&x.User.IsActive&&(x.IsLeader||request.Assignments.Select(a=>a.UserId).Contains(x.UserId))).Select(x=>x.UserId).ToListAsync(ct);
            // Existing sponsor obligations and common tasks have their own deadline reminder.
            var linkedTask=await db.WorkItems.AnyAsync(x=>!x.IsArchived&&(x.MediaRequestId==request.Id||request.SponsorObligationId!=null&&db.SponsorObligations.Any(o=>o.Id==request.SponsorObligationId&&o.WorkItemId==x.Id)),ct);
            if(!linkedTask&&request.DueAt is {} due&&due<until)count+=await NotifyAsync(recipients,"Medya tasarım teslimi","/Media/Details/"+request.Id,"media-due:"+request.Id,due,now,ct);
            if(request.ReviewDueAt is {} review&&review<until&&request.Stage==MediaStage.PendingReview)count+=await NotifyAsync(recipients,"Tasarım incelemesi","/Media/Details/"+request.Id,"media-review:"+request.Id,review,now,ct);
            foreach(var plan in request.PublishingPlans.Where(x=>x.PlannedAt<until&&x.Status is PublishingStatus.Scheduled or PublishingStatus.AwaitingPublication))
            {
                var user=await db.Memberships.Where(x=>x.CommitteeId==request.CommitteeId&&x.TermId==request.TermId&&x.UserId==plan.ResponsibleId&&x.User.IsActive).Select(x=>x.UserId).ToListAsync(ct);
                count+=await NotifyAsync(user.Concat(recipients),"Planlanan paylaşım","/Media/Details/"+request.Id,"media-publish:"+plan.Id,plan.PlannedAt,now,ct);
            }
        }
        return count;
    }
    private async Task<int> NotifyAsync(IEnumerable<Guid> users,string title,string link,string prefix,DateTimeOffset due,DateTimeOffset now,CancellationToken ct)
    {
        var count=0;var key=$"phase3-reminder:{prefix}:{due.UtcTicks}:{(due<now?"overdue":"soon")}";
        foreach(var user in users.Distinct())
        {
            if(await db.Notifications.AnyAsync(x=>x.UserId==user&&x.DeduplicationKey==key,ct))continue;
            var notification=new Notification{UserId=user,Title=(due<now?"Geciken: ":"Yaklaşan: ")+title,Link=link,DeduplicationKey=key};db.Notifications.Add(notification);
            try{await db.SaveChangesAsync(ct);count++;await push.SendAsync(user,ct);}
            catch(DbUpdateException)
            {
                // A second worker may insert the same unique key. Confirm that exact duplicate before treating it as success.
                db.ClearTracking();if(!await db.Notifications.AnyAsync(x=>x.UserId==user&&x.DeduplicationKey==key,ct))throw;
            }
        }
        return count;
    }
}
