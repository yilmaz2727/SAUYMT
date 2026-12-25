using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Application.Integration;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Controllers;

public sealed class SponsorshipController(ClubDbContext db,IClubAccess access,SponsorshipAccess permissions,SponsorshipOperations operations,SponsorshipQueries queries,IPhase3SourceAccess sources) : Controller
{
    private async Task OptionsAsync(CancellationToken ct)
    {
        ViewBag.Terms=new SelectList(await db.Terms.OrderByDescending(x=>x.IsActive).ThenByDescending(x=>x.StartsOn).ToListAsync(ct),"Id","Name");
        ViewBag.Companies=new SelectList(await db.Companies.Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync(ct),"Id","Name");
        ViewBag.Contacts=new SelectList(await db.CompanyContacts.Where(x=>x.IsActive).Select(x=>new{x.Id,Name=x.Company.Name+" · "+x.Name}).ToListAsync(ct),"Id","Name");
        ViewBag.Members=new SelectList(await db.Members.Where(x=>x.IsActive).OrderBy(x=>x.FirstName).ToListAsync(ct),"Id","FullName");
        ViewBag.Committees=new SelectList(await db.Committees.Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync(ct),"Id","Name");
        var eventIds=access.VisibleEvents().Select(x=>x.Id);var requestEventIds=permissions.Requests().Select(x=>x.EventId);
        ViewBag.Events=new SelectList(await db.Events.Where(x=>eventIds.Contains(x.Id)||requestEventIds.Contains(x.Id)).OrderBy(x=>x.Title).Select(x=>new{x.Id,x.Title}).ToListAsync(ct),"Id","Title");
        ViewBag.Requests=new SelectList(await permissions.Requests().OrderBy(x=>x.Title).Select(x=>new{x.Id,x.Title}).ToListAsync(ct),"Id","Title");
    }
    public async Task<IActionResult> Index(SponsorshipFilter filter,CancellationToken ct)
    { await OptionsAsync(ct);ViewBag.Filter=filter;return View(await queries.DashboardAsync(filter,ct)); }
    public async Task<IActionResult> Companies(string? q,string? sector,string? city,bool archived=false,int page=1,CancellationToken ct=default)
    {
        await permissions.RequireAreaAsync(false,ct);page=Math.Max(1,page);
        var query=db.Companies.AsNoTracking().Where(x=>x.IsActive!=archived);
        if(!string.IsNullOrWhiteSpace(q)){var text=q.ToUpper();query=query.Where(x=>x.Name.ToUpper().Contains(text));}
        if(!string.IsNullOrWhiteSpace(sector))query=query.Where(x=>x.Sector==sector);
        if(!string.IsNullOrWhiteSpace(city))query=query.Where(x=>x.City==city);
        ViewBag.Archived=archived;ViewBag.Sector=sector;ViewBag.City=city;ViewBag.CanManage=access.IsBoard||await db.Memberships.AnyAsync(x=>x.UserId==access.UserId&&x.IsLeader&&x.Committee.IsSponsorship&&!x.Term.IsArchived,ct);
        return View(new PagedList<Company>(await query.OrderBy(x=>x.Name).Skip((page-1)*20).Take(20).ToListAsync(ct),page,await query.CountAsync(ct),q));
    }
    public async Task<IActionResult> Company(Guid id,CancellationToken ct)
    {
        await permissions.RequireAreaAsync(false,ct);
        var entity=await db.Companies.Include(x=>x.Contacts).Include(x=>x.Assignments).ThenInclude(x=>x.User).SingleOrDefaultAsync(x=>x.Id==id,ct);if(entity==null)return NotFound();
        ViewBag.CanManage=entity.IsActive&&(access.IsBoard||await db.Memberships.AnyAsync(x=>x.UserId==access.UserId&&x.IsLeader&&x.Committee.IsSponsorship&&!x.Term.IsArchived,ct));
        ViewBag.Opportunities=await permissions.Opportunities().Include(x=>x.Term).Where(x=>x.CompanyId==id).OrderByDescending(x=>x.CreatedAt).ToListAsync(ct);
        ViewBag.Documents=await db.Documents.Where(x=>x.CompanyId==id).ToListAsync(ct);return View(entity);
    }
    public async Task<IActionResult> CompanyEdit(Guid? id,CancellationToken ct)
    {
        await permissions.RequireAreaAsync(true,ct);await OptionsAsync(ct);if(!id.HasValue)return View(new CompanyInput());
        var x=await db.Companies.Include(x=>x.Assignments).SingleAsync(x=>x.Id==id,ct);
        return View(new CompanyInput{Id=x.Id,Version=x.Version,Name=x.Name,Sector=x.Sector,Website=x.Website,Email=x.Email,Phone=x.Phone,LinkedIn=x.LinkedIn,City=x.City,Address=x.Address,Description=x.Description,PotentialSupport=x.PotentialSupport,Notes=x.Notes,IsActive=x.IsActive,UserIds=x.Assignments.Select(a=>a.UserId).ToList()});
    }
    [HttpPost] public async Task<IActionResult> CompanyEdit(CompanyInput input,CancellationToken ct)
    { if(!ModelState.IsValid){await permissions.RequireAreaAsync(true,ct);await OptionsAsync(ct);return View(input);}var id=await operations.SaveCompanyAsync(input,ct);TempData["Success"]="Firma kaydedildi.";return RedirectToAction(nameof(Company),new{id}); }
    public async Task<IActionResult> ContactEdit(Guid companyId,Guid? id,CancellationToken ct)
    {
        await permissions.RequireAreaAsync(true,ct);if(!id.HasValue)return View(new ContactInput{CompanyId=companyId});
        var x=await db.CompanyContacts.SingleAsync(x=>x.Id==id&&x.CompanyId==companyId,ct);
        return View(new ContactInput{Id=x.Id,Version=x.Version,CompanyId=x.CompanyId,Name=x.Name,Department=x.Department,Position=x.Position,Email=x.Email,Phone=x.Phone,LinkedIn=x.LinkedIn,PreferredMethod=x.PreferredMethod,IsPrimary=x.IsPrimary,IsActive=x.IsActive,Notes=x.Notes});
    }
    [HttpPost] public async Task<IActionResult> ContactEdit(ContactInput input,CancellationToken ct)
    { if(!ModelState.IsValid){await permissions.RequireAreaAsync(true,ct);return View(input);}await operations.SaveContactAsync(input,ct);return RedirectToAction(nameof(Company),new{id=input.CompanyId}); }
    public async Task<IActionResult> Requests(SponsorshipFilter filter,int page=1,CancellationToken ct=default)
    {
        var query=queries.Requests(filter).Include(x=>x.Event).Include(x=>x.CompetitionTeam);page=Math.Max(1,page);await OptionsAsync(ct);ViewBag.Filter=filter;
        return View(new PagedList<SponsorshipRequest>(await query.OrderByDescending(x=>x.CreatedAt).Skip((page-1)*20).Take(20).ToListAsync(ct),page,await query.CountAsync(ct),filter.Q));
    }
    public new async Task<IActionResult> Request(Guid id,CancellationToken ct)
    {
        var entity=await permissions.RequestAsync(id,false,ct);await OptionsAsync(ct);
        var open=await db.Terms.AnyAsync(x=>x.Id==entity.TermId&&!x.IsArchived,ct);
        ViewBag.CanSource=open&&await permissions.CanManageSourceAsync(entity,ct);
        ViewBag.CanManage=open&&await access.CanAccessAsync(entity.CommitteeId,entity.TermId,true,ct);
        ViewBag.CanOpportunity=await permissions.HasAreaAsync(ct)&&(await access.CanAccessAsync(entity.CommitteeId,entity.TermId,true,ct)||entity.Assignments.Any(x=>x.UserId==access.UserId));
        ViewBag.Opportunities=await permissions.Opportunities().Include(x=>x.Company).Where(x=>x.Requests.Any(r=>r.RequestId==id)).ToListAsync(ct);
        ViewBag.Summary=(await queries.EventSummaryAsyncForRequest(entity,ct));
        ViewBag.Tasks=await access.VisibleWork().Where(x=>x.SponsorshipRequestId==id).ToListAsync(ct);
        ViewBag.Documents=await db.Documents.Where(x=>x.SponsorshipRequestId==id).ToListAsync(ct);return View(entity);
    }
    public async Task<IActionResult> RequestEdit(Guid? eventId,Guid? id,CancellationToken ct,Guid? competitionTeamId=null)
    {
        await sources.RequireAsync(new(EventId:eventId,CompetitionTeamId:competitionTeamId),true,ct);
        if(!id.HasValue)return View(new RequestInput{EventId=eventId,CompetitionTeamId=competitionTeamId});
        var x=await db.SponsorshipRequests.SingleAsync(x=>x.Id==id&&x.EventId==eventId&&x.CompetitionTeamId==competitionTeamId,ct);
        await permissions.RequireSourceAsync(x,true,ct);
        return View(new RequestInput{Id=x.Id,Version=x.Version,OperationKey=x.OperationKey,EventId=x.EventId,CompetitionTeamId=x.CompetitionTeamId,Title=x.Title,Description=x.Description,Benefits=x.Benefits,DueAt=ClubTime.Local(x.DueAt),Priority=x.Priority,IsRequired=x.IsRequired});
    }
    [HttpPost] public async Task<IActionResult> RequestEdit(RequestInput input,CancellationToken ct)
    { if(!ModelState.IsValid)return View(input);var id=await operations.SaveRequestAsync(input,ct);return RedirectToAction(nameof(Request),new{id}); }
    public async Task<IActionResult> RequestItem(Guid requestId,Guid? id,CancellationToken ct)
    {
        var request=await permissions.RequestAsync(requestId,false,ct);await permissions.RequireSourceAsync(request,true,ct);
        if(!id.HasValue)return View(new RequestItemInput{RequestId=requestId});
        var item=await db.SponsorshipRequestItems.SingleAsync(x=>x.Id==id&&x.RequestId==requestId,ct);return View(new RequestItemInput{Id=item.Id,Version=item.Version,RequestId=requestId,Kind=item.Kind,Description=item.Description,Target=item.Target,Unit=item.Unit,Currency=item.Currency});
    }
    [HttpPost] public async Task<IActionResult> RequestItem(RequestItemInput input,CancellationToken ct)
    {if(!ModelState.IsValid)return View(input);await operations.SaveRequestItemAsync(input,ct);return RedirectToAction(nameof(Request),new{id=input.RequestId});}
    [HttpPost] public async Task<IActionResult> AssignRequest(Guid id,Guid version,List<Guid> users,RequestStatus status,CancellationToken ct)
    {await operations.AssignRequestAsync(id,version,users,status,ct);return RedirectToAction(nameof(Request),new{id});}
    public async Task<IActionResult> Opportunities(SponsorshipFilter filter,int page=1,CancellationToken ct=default)
    {
        await permissions.RequireAreaAsync(false,ct);await OptionsAsync(ct);page=Math.Max(1,page);var query=queries.Opportunities(filter);ViewBag.Filter=filter;
        ViewBag.Counts=await query.GroupBy(x=>x.Status).Select(g=>new{Status=g.Key,Count=g.Count()}).ToDictionaryAsync(x=>x.Status,x=>x.Count,ct);
        return View(new PagedList<SponsorshipOpportunity>(await query.Include(x=>x.Company).Include(x=>x.Assignments).ThenInclude(x=>x.User).Include(x=>x.Events).ThenInclude(x=>x.Event).OrderBy(x=>x.NextContactAt).Skip((page-1)*20).Take(20).ToListAsync(ct),page,await query.CountAsync(ct),filter.Q));
    }
    public async Task<IActionResult> Opportunity(Guid id,CancellationToken ct)
    {
        var entity=await permissions.OpportunityAsync(id,false,ct);
        ViewBag.Interactions=await db.SponsorshipInteractions.Include(x=>x.Actor).Include(x=>x.Contact).Where(x=>x.OpportunityId==id).OrderByDescending(x=>x.OccurredAt).ToListAsync(ct);
        ViewBag.History=await db.SponsorshipStatusHistories.Include(x=>x.Actor).Where(x=>x.OpportunityId==id).OrderByDescending(x=>x.CreatedAt).ToListAsync(ct);
        ViewBag.Agreement=await db.SponsorshipAgreements.FirstOrDefaultAsync(x=>x.OpportunityId==id,ct);
        ViewBag.Tasks=await access.VisibleWork().Where(x=>x.SponsorshipOpportunityId==id).ToListAsync(ct);
        ViewBag.Documents=await db.Documents.Where(x=>x.SponsorshipOpportunityId==id||x.SponsorshipInteraction!=null&&x.SponsorshipInteraction.OpportunityId==id).ToListAsync(ct);
        ViewBag.CanManage=await access.CanAccessAsync(entity.CommitteeId,entity.TermId,true,ct);return View(entity);
    }
    public async Task<IActionResult> OpportunityEdit(Guid? id,Guid? requestId,CancellationToken ct)
    {
        await permissions.RequireAreaAsync(false,ct);await OptionsAsync(ct);
        if(!id.HasValue)
        {
            var input=new OpportunityInput{TermId=await db.Terms.Where(x=>x.IsActive).Select(x=>x.Id).FirstOrDefaultAsync(ct),UserIds=[access.UserId]};
            if(requestId.HasValue){var r=await permissions.RequestAsync(requestId.Value,false,ct);input.RequestIds=[r.Id];input.TermId=r.TermId;input.EventIds=r.EventId is {} eventId?[eventId]:[];}
            return View(input);
        }
        var x=await permissions.OpportunityAsync(id.Value,true,ct);
        return View(new OpportunityInput{Id=x.Id,Version=x.Version,CompanyId=x.CompanyId,ContactId=x.ContactId,TermId=x.TermId,Title=x.Title,Kind=x.Kind,Expectations=x.Expectations,Benefits=x.Benefits,RequestedCash=x.RequestedCash,OfferedCash=x.OfferedCash,Currency=x.Currency,RequestedInKind=x.RequestedInKind,OfferedInKind=x.OfferedInKind,AgreedInKind=x.AgreedInKind,NextContactAt=x.NextContactAt.HasValue?ClubTime.Local(x.NextContactAt.Value):null,OfferDueAt=x.OfferDueAt.HasValue?ClubTime.Local(x.OfferDueAt.Value):null,ExpectedCloseAt=x.ExpectedCloseAt.HasValue?ClubTime.Local(x.ExpectedCloseAt.Value):null,Priority=x.Priority,Notes=x.Notes,UserIds=x.Assignments.Select(a=>a.UserId).ToList(),EventIds=x.Events.Select(e=>e.EventId).ToList(),RequestIds=x.Requests.Select(r=>r.RequestId).ToList()});
    }
    [HttpPost] public async Task<IActionResult> OpportunityEdit(OpportunityInput input,CancellationToken ct)
    {if(!ModelState.IsValid){await permissions.RequireAreaAsync(false,ct);await OptionsAsync(ct);return View(input);}var id=await operations.SaveOpportunityAsync(input,ct);return RedirectToAction(nameof(Opportunity),new{id});}
    [HttpPost] public async Task<IActionResult> ChangeStatus(Guid id,Guid version,OpportunityStatus status,string? explanation,CancellationToken ct)
    {await operations.ChangeOpportunityStatusAsync(id,version,status,explanation,ct);return RedirectToAction(nameof(Opportunity),new{id});}
    [HttpPost] public async Task<IActionResult> ReviewOpportunity(Guid id,Guid version,string? explanation,CancellationToken ct)
    {await operations.AcknowledgeOpportunityAsync(id,version,explanation,ct);return RedirectToAction(nameof(Opportunity),new{id});}
    [HttpPost] public async Task<IActionResult> Move([FromBody]SponsorMove move,CancellationToken ct)
    {
        try{await operations.ChangeOpportunityStatusAsync(move.Id,move.Version,move.Status,move.Explanation,ct);var version=await db.SponsorshipOpportunities.Where(x=>x.Id==move.Id).Select(x=>x.Version).SingleAsync(ct);return Json(new{ok=true,version});}
        catch(BusinessRuleException ex){return Conflict(new{ok=false,error=ex.Message});}
        catch(DbUpdateConcurrencyException){return Conflict(new{ok=false,error="Kayıt değiştirildi. Sayfayı yenileyin."});}
    }
    public async Task<IActionResult> Interaction(Guid opportunityId,CancellationToken ct)
    {var entity=await permissions.OpportunityAsync(opportunityId,true,ct);await OptionsAsync(ct);return View(new InteractionInput{OpportunityId=opportunityId,Version=entity.Version});}
    [HttpPost] public async Task<IActionResult> Interaction(InteractionInput input,CancellationToken ct)
    {if(!ModelState.IsValid){await permissions.OpportunityAsync(input.OpportunityId,true,ct);await OptionsAsync(ct);return View(input);}await operations.AddInteractionAsync(input,ct);return RedirectToAction(nameof(Opportunity),new{id=input.OpportunityId});}
    public async Task<IActionResult> Agreements(SponsorshipFilter filter,CancellationToken ct)
    {await permissions.RequireAreaAsync(false,ct);await OptionsAsync(ct);ViewBag.Filter=filter;var ids=queries.Opportunities(filter).Select(x=>x.Id);return View(await db.SponsorshipAgreements.Include(x=>x.Opportunity).ThenInclude(x=>x.Company).Where(x=>ids.Contains(x.OpportunityId)).OrderByDescending(x=>x.AgreedAt).ToListAsync(ct));}
    [HttpPost] public async Task<IActionResult> CreateAgreement(Guid opportunityId,Guid version,string? notes,CancellationToken ct)
    {var id=await operations.CreateAgreementAsync(opportunityId,version,notes,ct);return RedirectToAction(nameof(Agreement),new{id});}
    public async Task<IActionResult> Agreement(Guid id,CancellationToken ct)
    {
        var entity=await db.SponsorshipAgreements.Include(x=>x.Opportunity).ThenInclude(x=>x.Company).Include(x=>x.Items).ThenInclude(x=>x.Deliveries).Include(x=>x.Items).ThenInclude(x=>x.Allocations).ThenInclude(x=>x.RequestItem).SingleAsync(x=>x.Id==id,ct);
        await permissions.OpportunityAsync(entity.OpportunityId,false,ct);ViewBag.CanManage=await access.CanAccessAsync(entity.Opportunity.CommitteeId,entity.Opportunity.TermId,true,ct);
        ViewBag.Needs=new SelectList(await db.SponsorshipRequestItems.Where(x=>db.SponsorshipOpportunityRequests.Any(r=>r.OpportunityId==entity.OpportunityId&&r.RequestId==x.RequestId)).Select(x=>new{x.Id,Name=x.Request.Title+" · "+x.Description+" ("+x.Unit+")"}).ToListAsync(ct),"Id","Name");
        ViewBag.Obligations=await db.SponsorObligations.Include(x=>x.WorkItem).Where(x=>x.AgreementId==id).ToListAsync(ct);
        ViewBag.Documents=await db.Documents.Where(x=>x.SponsorshipAgreementId==id||x.SponsorshipDelivery!=null&&x.SponsorshipDelivery.Item.AgreementId==id).ToListAsync(ct);return View(entity);
    }
    public async Task<IActionResult> AgreementItem(Guid agreementId,CancellationToken ct)
    {var agreement=await db.SponsorshipAgreements.Include(x=>x.Opportunity).SingleAsync(x=>x.Id==agreementId,ct);await permissions.RequireScopeAsync(agreement.Opportunity.CommitteeId,agreement.Opportunity.TermId,true,ct);return View(new AgreementItemInput{AgreementId=agreementId,Version=agreement.Version,Currency=agreement.Opportunity.Currency});}
    [HttpPost] public async Task<IActionResult> AgreementItem(AgreementItemInput input,CancellationToken ct)
    {if(!ModelState.IsValid)return View(input);await operations.AddAgreementItemAsync(input,ct);return RedirectToAction(nameof(Agreement),new{id=input.AgreementId});}
    [HttpPost] public async Task<IActionResult> Allocate(Guid itemId,Guid version,Guid requestItemId,decimal value,CancellationToken ct)
    {await operations.AllocateAsync(itemId,version,requestItemId,value,ct);var id=await db.SponsorshipAgreementItems.Where(x=>x.Id==itemId).Select(x=>x.AgreementId).SingleAsync(ct);return RedirectToAction(nameof(Agreement),new{id});}
    [HttpPost] public async Task<IActionResult> DecideAgreement(Guid id,Guid version,bool approve,CancellationToken ct)
    {await operations.DecideAgreementAsync(id,version,approve,ct);return RedirectToAction(nameof(Agreement),new{id});}
    public async Task<IActionResult> Deliveries(SponsorshipFilter filter,CancellationToken ct)
    {await permissions.RequireAreaAsync(false,ct);await OptionsAsync(ct);ViewBag.Filter=filter;var ids=queries.Opportunities(filter).Select(x=>x.Id);return View(await db.SponsorshipAgreementItems.Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).ThenInclude(x=>x.Company).Include(x=>x.Deliveries).Where(x=>ids.Contains(x.Agreement.OpportunityId)&&x.Agreement.Status!=AgreementStatus.PendingApproval&&x.Agreement.Status!=AgreementStatus.Cancelled).OrderBy(x=>x.ExpectedAt).ToListAsync(ct));}
    public async Task<IActionResult> Delivery(Guid itemId,CancellationToken ct)
    {var item=await db.SponsorshipAgreementItems.Include(x=>x.Agreement).SingleAsync(x=>x.Id==itemId,ct);await permissions.OpportunityAsync(item.Agreement.OpportunityId,true,ct);return View(new DeliveryInput{ItemId=itemId,Version=item.Version});}
    [HttpPost] public async Task<IActionResult> Delivery(DeliveryInput input,CancellationToken ct)
    {if(!ModelState.IsValid)return View(input);await operations.DeliverAsync(input,ct);var id=await db.SponsorshipAgreementItems.Where(x=>x.Id==input.ItemId).Select(x=>x.AgreementId).SingleAsync(ct);return RedirectToAction(nameof(Agreement),new{id});}
    public async Task<IActionResult> SponsorTask(Guid? requestId,Guid? opportunityId,Guid? agreementId,CancellationToken ct)
    {
        if(requestId.HasValue)await permissions.RequestAsync(requestId.Value,true,ct);
        else {var oid=opportunityId??await db.SponsorshipAgreements.Where(x=>x.Id==agreementId).Select(x=>x.OpportunityId).SingleAsync(ct);var op=await permissions.OpportunityAsync(oid,true,ct);await permissions.RequireScopeAsync(op.CommitteeId,op.TermId,true,ct);}
        await OptionsAsync(ct);return View(new SponsorTaskInput{RequestId=requestId,OpportunityId=opportunityId,AgreementId=agreementId});
    }
    [HttpPost] public async Task<IActionResult> SponsorTask(SponsorTaskInput input,CancellationToken ct)
    {if(!ModelState.IsValid){await OptionsAsync(ct);return View(input);}var id=await operations.CreateTaskAsync(input,ct);TempData["Success"]="Görev oluşturuldu ve sorumluya bildirim gönderildi.";return input.AgreementId.HasValue?RedirectToAction(nameof(Agreement),new{id=input.AgreementId}):input.RequestId.HasValue?RedirectToAction(nameof(Request),new{id=input.RequestId}):RedirectToAction(nameof(Opportunity),new{id=input.OpportunityId});}
    public async Task<IActionResult> Obligations(CancellationToken ct)
    {
        var visible=access.VisibleWork().Select(x=>x.Id);var opportunities=permissions.Opportunities().Select(x=>x.Id);
        var rows=await db.SponsorObligations.Include(x=>x.WorkItem).ThenInclude(x=>x.Committee).Include(x=>x.WorkItem).ThenInclude(x=>x.Assignments).Where(x=>visible.Contains(x.WorkItemId)||opportunities.Contains(x.Agreement.OpportunityId)).OrderBy(x=>x.WorkItem.DueAt).ToListAsync(ct);
        var ids=rows.Select(x=>x.Id).ToArray();
        var media=await db.MediaRequests.Where(x=>x.SponsorObligationId!=null&&ids.Contains(x.SponsorObligationId.Value)&&!x.IsArchived).Select(x=>new{ObligationId=x.SponsorObligationId!.Value,Summary=new EventMediaSummary(x.Id,x.Title,x.ContentType,x.Stage,x.DueAt,x.ApprovedVersionId!=null,x.PublishingPlans.Count(p=>p.Status==Domain.Media.PublishingStatus.Published))}).ToListAsync(ct);
        ViewBag.MediaProgress=media.GroupBy(x=>x.ObligationId).ToDictionary(x=>x.Key,x=>x.Select(y=>y.Summary).ToList());
        var creators=new HashSet<Guid>();
        foreach(var row in rows)try{await sources.RequireAsync(new(SponsorObligationId:row.Id),true,ct);creators.Add(row.Id);}catch(AccessDeniedException){}catch(BusinessRuleException){}
        ViewBag.MediaCreators=creators;
        return View(rows);
    }
    [HttpPost] public async Task<IActionResult> ObligationEvidence(Guid id,Guid version,string? evidence,CancellationToken ct)
    {
        await operations.SaveObligationEvidenceAsync(id,version,evidence,ct);return RedirectToAction(nameof(Obligations));
    }
}
