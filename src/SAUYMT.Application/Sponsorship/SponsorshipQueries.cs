using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;
using SAUYMT.Application.Integration;

namespace SAUYMT.Application.Sponsorship;

public sealed class SponsorshipFilter
{
    public Guid? TermId {get;set;}
    public Guid? EventId {get;set;}
    public Guid? CompetitionTeamId {get;set;}
    public Guid? CompanyId {get;set;}
    public Guid? UserId {get;set;}
    public DateTime? From {get;set;}
    public DateTime? To {get;set;}
    public string? Q {get;set;}
    public string Mode {get;set;}="list";
}
public sealed record MoneyTotal(string Currency,decimal Requested,decimal Agreed,decimal Received);
public sealed record InKindTotal(SupportKind Kind,string Unit,decimal Committed,decimal Received);
public sealed record SponsorCalendarEntry(string Title,DateTimeOffset Start,DateTimeOffset End,string Url,string Color="#8a64ac");
public sealed class SponsorshipDashboard
{
    public int Overdue {get;set;}
    public int Companies {get;set;}
    public Dictionary<OpportunityStatus,int> Counts {get;set;}=[];
    public int PendingRequests {get;set;}
    public List<SponsorshipOpportunity> Followups {get;set;}=[];
    public List<MoneyTotal> Money {get;set;}=[];
    public List<InKindTotal> InKind {get;set;}=[];
    public List<WorkItem> Tasks {get;set;}=[];
}
public sealed record NeedSummary(Guid Id,string Description,SupportKind Kind,string Unit,string Currency,decimal Target,decimal Agreed,decimal Received,DateTimeOffset? NextExpectedAt=null);
public sealed record RequestSummary(Guid Id,string Title,RequestStatus Status,bool IsRequired,bool NeedsReview,List<string> Owners,List<NeedSummary> Needs,List<string> Companies,int DiscussionCount=0);
public sealed record EventObligationSummary(string Title,Domain.Tasks.WorkStatus Status,DateTimeOffset DueAt);
public sealed class SponsorshipQueries(IClubDbContext db,IClubAccess access,SponsorshipAccess permissions,TimeProvider clock,IPhase3SourceAccess? sources=null)
{
    public IQueryable<SponsorshipOpportunity> Opportunities(SponsorshipFilter filter)
    {
        var query=permissions.Opportunities();
        if(filter.TermId.HasValue)query=query.Where(x=>x.TermId==filter.TermId);
        if(filter.CompanyId.HasValue)query=query.Where(x=>x.CompanyId==filter.CompanyId);
        if(filter.EventId.HasValue)query=query.Where(x=>x.Events.Any(e=>e.EventId==filter.EventId));
        if(filter.CompetitionTeamId.HasValue)query=query.Where(x=>x.Requests.Any(r=>r.Request.CompetitionTeamId==filter.CompetitionTeamId));
        if(filter.UserId.HasValue)query=query.Where(x=>x.Assignments.Any(a=>a.UserId==filter.UserId));
        if(filter.From.HasValue){var start=Common.ClubTime.ToUtc(filter.From.Value.Date);query=query.Where(x=>x.CreatedAt>=start);}
        if(filter.To.HasValue){var end=Common.ClubTime.ToUtc(filter.To.Value.Date.AddDays(1));query=query.Where(x=>x.CreatedAt<end);}
        if(!string.IsNullOrWhiteSpace(filter.Q)){var q=filter.Q.ToUpper();query=query.Where(x=>x.Title.ToUpper().Contains(q)||x.Company.Name.ToUpper().Contains(q));}
        return query;
    }
    public IQueryable<SponsorshipRequest> Requests(SponsorshipFilter filter)
    {
        var query=permissions.Requests();
        if(filter.TermId.HasValue)query=query.Where(x=>x.TermId==filter.TermId);
        if(filter.EventId.HasValue)query=query.Where(x=>x.EventId==filter.EventId);
        if(filter.CompetitionTeamId.HasValue)query=query.Where(x=>x.CompetitionTeamId==filter.CompetitionTeamId);
        if(filter.UserId.HasValue)query=query.Where(x=>x.Assignments.Any(a=>a.UserId==filter.UserId));
        if(filter.CompanyId.HasValue)query=query.Where(x=>db.SponsorshipOpportunityRequests.Any(r=>r.RequestId==x.Id&&r.Opportunity.CompanyId==filter.CompanyId));
        if(filter.From.HasValue){var start=Common.ClubTime.ToUtc(filter.From.Value.Date);query=query.Where(x=>x.CreatedAt>=start);}
        if(filter.To.HasValue){var end=Common.ClubTime.ToUtc(filter.To.Value.Date.AddDays(1));query=query.Where(x=>x.CreatedAt<end);}
        if(!string.IsNullOrWhiteSpace(filter.Q)){var q=filter.Q.ToUpper();query=query.Where(x=>x.Title.ToUpper().Contains(q));}
        return query;
    }
    public async Task<SponsorshipDashboard> DashboardAsync(SponsorshipFilter filter,CancellationToken ct=default)
    {
        await permissions.RequireAreaAsync(false,ct);var query=Opportunities(filter);var ids=query.Select(x=>x.Id);
        var model=new SponsorshipDashboard{Companies=await db.Companies.CountAsync(x=>x.IsActive&&(!filter.CompanyId.HasValue||x.Id==filter.CompanyId),ct),Counts=await query.GroupBy(x=>x.Status).Select(g=>new{Status=g.Key,Count=g.Count()}).ToDictionaryAsync(x=>x.Status,x=>x.Count,ct),PendingRequests=await Requests(filter).CountAsync(x=>x.Status!=RequestStatus.Fulfilled&&x.Status!=RequestStatus.Cancelled,ct)};
        model.Overdue=await query.CountAsync(x=>x.NextContactAt<clock.GetUtcNow()&&x.Status!=OpportunityStatus.Won&&x.Status!=OpportunityStatus.Lost&&x.Status!=OpportunityStatus.Closed,ct);
        var items=await db.SponsorshipAgreementItems.Include(x=>x.Agreement).Include(x=>x.Deliveries).Where(x=>ids.Contains(x.Agreement.OpportunityId)&&x.Agreement.Status!=AgreementStatus.Cancelled&&x.Agreement.Status!=AgreementStatus.PendingApproval).ToListAsync(ct);
        var requested=await query.GroupBy(x=>x.Currency).Select(g=>new{Currency=g.Key,Value=g.Sum(x=>x.RequestedCash)}).ToListAsync(ct);
        model.Money=requested.Select(x=>x.Currency).Union(items.Where(x=>x.Kind==SupportKind.Cash).Select(x=>x.Currency)).Distinct().Select(currency=>new MoneyTotal(currency,requested.Where(x=>x.Currency==currency).Sum(x=>x.Value),items.Where(x=>x.Kind==SupportKind.Cash&&x.Currency==currency).Sum(x=>x.Committed),items.Where(x=>x.Kind==SupportKind.Cash&&x.Currency==currency).Sum(x=>x.Received))).ToList();
        model.InKind=items.Where(x=>x.Kind!=SupportKind.Cash).GroupBy(x=>new{x.Kind,x.Unit}).Select(g=>new InKindTotal(g.Key.Kind,g.Key.Unit,g.Sum(x=>x.Committed),g.Sum(x=>x.Received))).ToList();
        if(filter.EventId.HasValue||filter.CompetitionTeamId.HasValue)
        {
            // Event reports use allocations, never the full shared contract amount.
            var allocations=await db.SponsorshipAgreementAllocations.Include(x=>x.Item).ThenInclude(x=>x.Deliveries).Where(x=>ids.Contains(x.Item.Agreement.OpportunityId)&&(filter.EventId.HasValue?x.RequestItem.Request.EventId==filter.EventId:x.RequestItem.Request.CompetitionTeamId==filter.CompetitionTeamId)&&x.Item.Agreement.Status!=AgreementStatus.Cancelled&&x.Item.Agreement.Status!=AgreementStatus.PendingApproval).ToListAsync(ct);
            var visibleRequests=Requests(filter).Select(x=>x.Id);
            var goals=await db.SponsorshipRequestItems.Where(x=>visibleRequests.Contains(x.RequestId)&&x.Kind==SupportKind.Cash).GroupBy(x=>x.Currency).Select(g=>new{Currency=g.Key,Value=g.Sum(x=>x.Target)}).ToListAsync(ct);
            model.Money=goals.Select(x=>x.Currency).Union(allocations.Where(x=>x.Item.Kind==SupportKind.Cash).Select(x=>x.Item.Currency)).Distinct().Select(currency=>new MoneyTotal(currency,goals.Where(x=>x.Currency==currency).Sum(x=>x.Value),allocations.Where(x=>x.Item.Kind==SupportKind.Cash&&x.Item.Currency==currency).Sum(x=>x.Value),allocations.Where(x=>x.Item.Kind==SupportKind.Cash&&x.Item.Currency==currency).Sum(x=>x.Value*Math.Min(1,x.Item.Received/x.Item.Committed)))).ToList();
            model.InKind=allocations.Where(x=>x.Item.Kind!=SupportKind.Cash).GroupBy(x=>new{x.Item.Kind,x.Item.Unit}).Select(g=>new InKindTotal(g.Key.Kind,g.Key.Unit,g.Sum(x=>x.Value),g.Sum(x=>x.Value*Math.Min(1,x.Item.Received/x.Item.Committed)))).ToList();
        }
        model.Followups=await query.Include(x=>x.Company).Where(x=>x.NextContactAt!=null&&x.Status!=OpportunityStatus.Won&&x.Status!=OpportunityStatus.Lost&&x.Status!=OpportunityStatus.Closed).OrderBy(x=>x.NextContactAt).Take(12).ToListAsync(ct);
        model.Tasks=await access.VisibleWork().Include(x=>x.Assignments).Where(x=>!x.IsArchived&&(x.SponsorshipOpportunityId!=null||x.SponsorshipRequestId!=null)&&(!filter.TermId.HasValue||x.TermId==filter.TermId)&&x.Status!=WorkStatus.Completed&&x.Status!=WorkStatus.Cancelled).OrderBy(x=>x.DueAt).Take(10).ToListAsync(ct);
        return model;
    }
    public async Task<List<RequestSummary>> EventSummaryAsync(Guid eventId,CancellationToken ct=default)
    {
        var parent=await db.Events.SingleAsync(x=>x.Id==eventId,ct);await access.RequireAsync(parent.CommitteeId,parent.TermId,false,ct);
        return await BuildSummaryAsync(eventId,null,ct);
    }
    public async Task<RequestSummary> EventSummaryAsyncForRequest(SponsorshipRequest request,CancellationToken ct=default)
    {await permissions.RequestAsync(request.Id,false,ct);return (await BuildSummaryAsync(request.EventId,request.CompetitionTeamId,ct)).Single(x=>x.Id==request.Id);}
    public async Task<List<RequestSummary>> TeamSummaryAsync(Guid teamId,CancellationToken ct=default)
    {
        if(sources==null)throw new AccessDeniedException();await sources.RequireAsync(new(CompetitionTeamId:teamId),false,ct);
        return await BuildSummaryAsync(null,teamId,ct);
    }
    private async Task<List<RequestSummary>> BuildSummaryAsync(Guid? eventId,Guid? teamId,CancellationToken ct)
    {
        var requestIds=db.SponsorshipRequests.Where(x=>eventId.HasValue?x.EventId==eventId:x.CompetitionTeamId==teamId).Select(x=>x.Id);
        var requests=await db.SponsorshipRequests.Include(x=>x.Items).Include(x=>x.Assignments).ThenInclude(x=>x.User).Where(x=>requestIds.Contains(x.Id)).ToListAsync(ct);
        var allocations=await db.SponsorshipAgreementAllocations.Include(x=>x.Item).ThenInclude(x=>x.Deliveries).Include(x=>x.Item).ThenInclude(x=>x.Agreement).ThenInclude(x=>x.Opportunity).ThenInclude(x=>x.Company).Where(x=>requestIds.Contains(x.RequestItem.RequestId)&&x.Item.Agreement.Status!=AgreementStatus.PendingApproval&&x.Item.Agreement.Status!=AgreementStatus.Cancelled).ToListAsync(ct);
        var discussions=await db.SponsorshipOpportunityRequests.Where(x=>requestIds.Contains(x.RequestId)).Select(x=>new{x.RequestId,x.Opportunity.CompanyId}).Distinct().ToListAsync(ct);
        return requests.Select(r=>new RequestSummary(r.Id,r.Title,r.Status,r.IsRequired,r.NeedsReview,r.Assignments.Select(a=>a.User.FullName).ToList(),r.Items.Select(i=>new NeedSummary(i.Id,i.Description,i.Kind,i.Unit,i.Currency,i.Target,allocations.Where(a=>a.RequestItemId==i.Id).Sum(a=>a.Value),allocations.Where(a=>a.RequestItemId==i.Id).Sum(a=>a.Value*Math.Min(1,a.Item.Received/a.Item.Committed)),allocations.Where(a=>a.RequestItemId==i.Id&&a.Item.Received<a.Item.Committed).Select(a=>(DateTimeOffset?)a.Item.ExpectedAt).Min())).ToList(),allocations.Where(a=>r.Items.Any(i=>i.Id==a.RequestItemId)).Select(a=>a.Item.Agreement.Opportunity.Company.Name).Distinct().ToList(),discussions.Count(d=>d.RequestId==r.Id))).ToList();
    }
    public async Task<List<EventObligationSummary>> EventObligationsAsync(Guid eventId,CancellationToken ct=default)
    {
        var parent=await db.Events.SingleAsync(x=>x.Id==eventId,ct);await access.RequireAsync(parent.CommitteeId,parent.TermId,false,ct);
        return await db.SponsorObligations.Where(o=>db.SponsorshipAgreementAllocations.Any(a=>a.Item.AgreementId==o.AgreementId&&a.RequestItem.Request.EventId==eventId)).Select(x=>new EventObligationSummary(x.WorkItem.Title,x.WorkItem.Status,x.WorkItem.DueAt)).ToListAsync(ct);
    }
    public async Task<List<SponsorCalendarEntry>> CalendarAsync(DateTimeOffset from,DateTimeOffset to,Guid? termId,CancellationToken ct=default)
    {
        var ids=Opportunities(new(){TermId=termId}).Select(x=>x.Id);var rows=new List<SponsorCalendarEntry>();
        var opportunities=await permissions.Opportunities().Where(x=>ids.Contains(x.Id)).ToListAsync(ct);
        foreach(var opportunity in opportunities)
        {
            if(opportunity.NextContactAt is {} next&&next>=from&&next<to)rows.Add(new("Firma takibi · "+opportunity.Title,next,next,"/Sponsorship/Opportunity/"+opportunity.Id));
            if(opportunity.OfferDueAt is {} offer&&offer>=from&&offer<to)rows.Add(new("Teklif teslimi · "+opportunity.Title,offer,offer,"/Sponsorship/Opportunity/"+opportunity.Id));
        }
        var interactions=await db.SponsorshipInteractions.Where(x=>ids.Contains(x.OpportunityId)&&x.OccurredAt>=from&&x.OccurredAt<to).ToListAsync(ct);
        rows.AddRange(interactions.Select(x=>new SponsorCalendarEntry("Firma iletişimi",x.OccurredAt,x.OccurredAt,"/Sponsorship/Opportunity/"+x.OpportunityId)));
        var agreements=await db.SponsorshipAgreements.Where(x=>ids.Contains(x.OpportunityId)&&x.AgreedAt>=from&&x.AgreedAt<to).ToListAsync(ct);
        rows.AddRange(agreements.Select(x=>new SponsorCalendarEntry("Sponsorluk anlaşması",x.AgreedAt,x.AgreedAt,"/Sponsorship/Agreement/"+x.Id)));
        var items=await db.SponsorshipAgreementItems.Where(x=>ids.Contains(x.Agreement.OpportunityId)&&x.Agreement.Status!=AgreementStatus.PendingApproval&&x.Agreement.Status!=AgreementStatus.Cancelled&&x.Deliveries.Sum(d=>d.Value)<x.Committed&&x.ExpectedAt>=from&&x.ExpectedAt<to).ToListAsync(ct);
        rows.AddRange(items.Select(x=>new SponsorCalendarEntry("Beklenen destek · "+x.Description,x.ExpectedAt,x.ExpectedAt,"/Sponsorship/Agreement/"+x.AgreementId)));
        return rows;
    }
}
