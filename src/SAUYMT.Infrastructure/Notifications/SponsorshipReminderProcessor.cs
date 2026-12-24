using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.Infrastructure.Notifications;

public sealed class SponsorshipReminderOptions
{
    public bool Enabled {get;set;}=true;
    public int LookAheadHours {get;set;}=24;
}
public sealed class SponsorshipReminderProcessor(ClubDbContext db,TimeProvider clock,INotificationPush push,IOptions<SponsorshipReminderOptions> options)
{
    public async Task<int> RunAsync(CancellationToken ct=default)
    {
        if(!options.Value.Enabled)return 0;var now=clock.GetUtcNow();var until=now.AddHours(Math.Clamp(options.Value.LookAheadHours,1,168));var count=0;
        var opportunities=await db.SponsorshipOpportunities.Include(x=>x.Assignments).Where(x=>!x.Term.IsArchived&&x.Status!=OpportunityStatus.Won&&x.Status!=OpportunityStatus.Lost&&x.Status!=OpportunityStatus.Closed).ToListAsync(ct);
        foreach(var op in opportunities)
        foreach(var (type,date) in new[]{("followup",op.NextContactAt),("offer",op.OfferDueAt)})
            if(date.HasValue&&date<until)count+=await NotifyAsync(op.Assignments.Select(x=>x.UserId),op.Title,"/Sponsorship/Opportunity/"+op.Id,$"{type}:{op.Id}",date.Value,now,ct);
        var items=await db.SponsorshipAgreementItems.Include(x=>x.Deliveries).Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).ThenInclude(x=>x.Assignments).Where(x=>x.ExpectedAt<until&&!x.Agreement.Opportunity.Term.IsArchived&&x.Agreement.Status!=AgreementStatus.Cancelled&&x.Agreement.Status!=AgreementStatus.PendingApproval).ToListAsync(ct);
        foreach(var item in items.Where(x=>x.Received<x.Committed))count+=await NotifyAsync(item.Agreement.Opportunity.Assignments.Select(x=>x.UserId),"Destek teslimi: "+item.Description,"/Sponsorship/Agreement/"+item.AgreementId,$"support:{item.Id}",item.ExpectedAt,now,ct);
        return count;
    }
    private async Task<int> NotifyAsync(IEnumerable<Guid> users,string title,string link,string prefix,DateTimeOffset due,DateTimeOffset now,CancellationToken ct)
    {
        var count=0;var key=$"sponsor-reminder:{prefix}:{due.UtcTicks}:{(due<now?"overdue":"soon")}";
        foreach(var user in users.Distinct())
        {
            if(await db.Notifications.AnyAsync(x=>x.UserId==user&&x.DeduplicationKey==key,ct))continue;
            var text=(due<now?"Geciken işlem: ":"Yaklaşan işlem: ")+title;
            var notification=new Notification{UserId=user,Title=text.Length>240?text[..240]:text,Link=link,DeduplicationKey=key};db.Notifications.Add(notification);
            try{await db.SaveChangesAsync(ct);count++;await push.SendAsync(user,ct);}
            catch(DbUpdateException ex) when(ex.InnerException is PostgresException{SqlState:PostgresErrorCodes.UniqueViolation}){db.Entry(notification).State=EntityState.Detached;}
        }
        return count;
    }
}
