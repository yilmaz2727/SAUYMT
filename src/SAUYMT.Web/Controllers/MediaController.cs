using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Media;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Operations;
using SAUYMT.Web.Models;
namespace SAUYMT.Web.Controllers;
public sealed class MediaController(IMediaDbContext db,IClubAccess access,MediaAccess permissions,MediaOperations operations,MediaQueries queries) : Controller
{
 async Task OptionsAsync(MediaRequest? request,CancellationToken ct) {
  ViewBag.Terms=new SelectList(await db.Terms.OrderByDescending(x=>x.IsActive).ThenByDescending(x=>x.StartsOn).ToListAsync(ct),"Id","Name");
  var scopes=access.VisibleMemberships().Where(m=>m.IsLeader).Select(m=>m.CommitteeId);
  ViewBag.Committees=new SelectList(await db.Committees.Where(c=>c.IsActive&&(access.IsBoard||scopes.Contains(c.Id))).OrderBy(c=>c.Name).ToListAsync(ct),"Id","Name");
  ViewBag.Events=new SelectList(await access.VisibleEvents().Where(x=>!x.IsArchived).OrderBy(x=>x.Title).Select(x=>new{x.Id,x.Title}).ToListAsync(ct),"Id","Title");
  ViewBag.Members=new SelectList(request==null?[]:await db.Memberships.Where(m=>m.CommitteeId==request.CommitteeId&&m.TermId==request.TermId&&m.User.IsActive).Select(m=>new{m.User.Id,Name=m.User.FirstName+" "+m.User.LastName}).ToListAsync(ct),"Id","Name");
 }
 public async Task<IActionResult> Index(MediaFilter filter,CancellationToken ct) {ViewBag.Filter=filter;await OptionsAsync(null,ct);return View(await queries.DashboardAsync(filter,ct));}
 public async Task<IActionResult> Requests(MediaFilter filter,int page=1,CancellationToken ct=default) {
  var q=await queries.FilterAsync(filter,ct);page=Math.Max(1,page);ViewBag.Filter=filter;await OptionsAsync(null,ct);
  return View(new PagedList<MediaRequest>(await q.OrderBy(x=>x.Priority).ThenBy(x=>x.DueAt).Skip((page-1)*20).Take(20).ToListAsync(ct),page,await q.CountAsync(ct),filter.Q));
 }
 public async Task<IActionResult> Board(MediaFilter filter,int page=1,CancellationToken ct=default) {
  page=Math.Max(1,page);var q=await queries.FilterAsync(filter,ct);ViewBag.Filter=filter;await OptionsAsync(null,ct);
  // Every page has a bounded set of complete cards; list is the keyboard-accessible alternative.
  return View(new PagedList<MediaRequest>(await q.OrderBy(x=>x.Priority).ThenBy(x=>x.DueAt).Skip((page-1)*20).Take(20).ToListAsync(ct),page,await q.CountAsync(ct),filter.Q));
 }
 public async Task<IActionResult> Details(Guid id,CancellationToken ct) {
  var x=await permissions.RequireRequestAsync(id,false,ct);await OptionsAsync(x,ct);
  ViewBag.CanManage=await permissions.CanManageAsync(x,ct)&&!x.IsArchived&&!await db.Terms.AnyAsync(t=>t.Id==x.TermId&&t.IsArchived,ct);
  ViewBag.CanDesign=await permissions.CanDesignAsync(x,ct)&&!x.IsArchived&&!await db.Terms.AnyAsync(t=>t.Id==x.TermId&&t.IsArchived,ct);
  var reviewer=false;try {await permissions.RequireReviewerAsync(id,ct);reviewer=true;}catch(AccessDeniedException){}catch(SAUYMT.Domain.Common.BusinessRuleException){}
  ViewBag.CanReview=reviewer;ViewBag.IsBoard=access.IsBoard;
  ViewBag.Versions=await db.MediaContentVersions.Include(v=>v.UploadedBy).Include(v=>v.Reviews).ThenInclude(r=>r.Reviewer).Where(v=>v.MediaRequestId==id).OrderByDescending(v=>v.Number).ToListAsync(ct);
  ViewBag.RequestDocuments=await db.Documents.Where(d=>d.MediaRequestId==id).OrderBy(d=>d.CreatedAt).ToListAsync(ct);
  ViewBag.Plans=await db.MediaPublishingPlans.Include(p=>p.Responsible).Where(p=>p.MediaRequestId==id).OrderBy(p=>p.PlannedAt).ToListAsync(ct);
  ViewBag.History=await db.MediaStatusHistories.Include(h=>h.Actor).Where(h=>h.MediaRequestId==id).OrderByDescending(h=>h.CreatedAt).ToListAsync(ct);
  var ids=await db.MediaContentVersions.Where(v=>v.MediaRequestId==id).Select(v=>v.Id).ToListAsync(ct);
  var versionFiles=new Dictionary<Guid,List<Document>>();foreach(var versionId in ids)versionFiles[versionId]=await db.Documents.Where(d=>EF.Property<Guid?>(d,"MediaContentVersionId")==versionId).ToListAsync(ct);ViewBag.VersionDocuments=versionFiles;
  return View(x);
 }
 public async Task<IActionResult> RequestEdit(MediaRequestInput input,Guid? id,CancellationToken ct) {
  if(id.HasValue) {
   var x=await permissions.RequireReviewerAsync(id.Value,ct);input=new(){Id=x.Id,Version=x.Version,OperationKey=x.OperationKey,EventId=x.EventId,CompetitionId=x.CompetitionId,CompetitionTeamId=x.CompetitionTeamId,SponsorshipAgreementId=x.SponsorshipAgreementId,SponsorObligationId=x.SponsorObligationId,AnnouncementId=x.AnnouncementId,
    SourceCommitteeId=x.SourceCommitteeId,TermId=x.TermId,Title=x.Title,Description=x.Description,ContentType=x.ContentType,Format=x.Format,RequiredInformation=x.RequiredInformation,References=x.References,LogoRequirements=x.LogoRequirements,Audience=x.Audience,Priority=x.Priority,
    DueAt=x.DueAt.HasValue?ClubTime.Local(x.DueAt.Value):null,ReviewDueAt=x.ReviewDueAt.HasValue?ClubTime.Local(x.ReviewDueAt.Value):null,DesiredPublishAt=x.DesiredPublishAt.HasValue?ClubTime.Local(x.DesiredPublishAt.Value):null,IsRequired=x.IsRequired,RequiresBoardApproval=x.RequiresBoardApproval};
  }
  await OptionsAsync(null,ct);return View(input);
 }
 [HttpPost] public async Task<IActionResult> SaveRequest(MediaRequestInput input,CancellationToken ct) {
  if(!ModelState.IsValid){await OptionsAsync(null,ct);return View("RequestEdit",input);}var id=await operations.SaveRequestAsync(input,ct);return RedirectToAction(nameof(Details),new{id});
 }
 [HttpPost] public async Task<IActionResult> Assign(Guid id,Guid version,List<Guid> users,CancellationToken ct) {await operations.AssignAsync(id,version,users,ct);return RedirectToAction(nameof(Details),new{id});}
 [HttpPost] public async Task<IActionResult> Transition(Guid id,Guid version,MediaStage next,string? reason,CancellationToken ct) {await operations.TransitionAsync(id,version,next,reason,ct);return RedirectToAction(nameof(Details),new{id});}
 [HttpPost] public async Task<IActionResult> Move([FromBody] MediaBoardMove? input,CancellationToken ct) {
  if(input==null||!ModelState.IsValid)return BadRequest(new{ok=false,error="Taşıma bilgileri geçersiz."});
  try {await operations.TransitionAsync(input.Id,input.Version,input.Next,"Kanban panosundan taşındı.",ct);return Json(new{ok=true,version=await db.MediaRequests.Where(x=>x.Id==input.Id).Select(x=>x.Version).SingleAsync(ct)});}
  catch(SAUYMT.Domain.Common.BusinessRuleException ex){return Conflict(new{ok=false,error=ex.Message});}
  catch(DbUpdateConcurrencyException){return Conflict(new{ok=false,error="Kayıt değişti. Sayfayı yenileyip tekrar deneyin."});}
 }
 [HttpPost] public async Task<IActionResult> AddVersion(MediaVersionInput input,CancellationToken ct) {
  if(!ModelState.IsValid)return BadRequest();await operations.AddVersionAsync(input,ct);return RedirectToAction(nameof(Details),new{id=input.MediaRequestId});
 }
 [HttpPost] public async Task<IActionResult> SubmitVersion(Guid id,Guid version,CancellationToken ct) {var v=await permissions.RequireVersionAsync(id,false,ct);await operations.SubmitVersionAsync(id,version,ct);return RedirectToAction(nameof(Details),new{id=v.MediaRequestId});}
 [HttpPost] public async Task<IActionResult> Review(Guid id,Guid parentVersion,MediaReviewDecision decision,string? comment,CancellationToken ct) {var v=await permissions.RequireVersionAsync(id,false,ct);await operations.ReviewAsync(id,parentVersion,decision,comment,ct);return RedirectToAction(nameof(Details),new{id=v.MediaRequestId});}
 public async Task<IActionResult> PlanEdit(Guid requestId,Guid? id,CancellationToken ct) {
  var x=await permissions.RequireManagerAsync(requestId,ct);await OptionsAsync(x,ct);
  var input=new MediaPlanInput{MediaRequestId=requestId,ParentVersion=x.Version,MediaContentVersionId=x.ApprovedVersionId??Guid.Empty,PlannedAt=ClubTime.Local(x.DesiredPublishAt??DateTimeOffset.UtcNow.AddDays(1))};
  if(id.HasValue) {
   var p=await db.MediaPublishingPlans.SingleOrDefaultAsync(p=>p.Id==id&&p.MediaRequestId==requestId,ct);if(p==null)return NotFound();
   input=new(){Id=p.Id,Version=p.Version,ParentVersion=x.Version,OperationKey=p.OperationKey,MediaRequestId=p.MediaRequestId,MediaContentVersionId=x.ApprovedVersionId??Guid.Empty,Platform=p.Platform,PlannedAt=ClubTime.Local(p.PlannedAt),Text=p.Text,Hashtags=p.Hashtags,ResponsibleId=p.ResponsibleId,Status=p.Status,PublishedAt=p.PublishedAt.HasValue?ClubTime.Local(p.PublishedAt.Value):null,PublishedUrl=p.PublishedUrl};
  }
  return View(input);
 }
 [HttpPost] public async Task<IActionResult> PlanEdit(MediaPlanInput input,CancellationToken ct) {
  if(!ModelState.IsValid){var x=await permissions.RequireManagerAsync(input.MediaRequestId,ct);await OptionsAsync(x,ct);return View(input);}
  await operations.SavePlanAsync(input,ct);return RedirectToAction(nameof(Details),new{id=input.MediaRequestId});
 }
 public async Task<IActionResult> Calendar(Guid? termId,CancellationToken ct) {
  var ids=await queries.VisibleIdsAsync(ct);ViewBag.TermId=termId;
  return View(await db.MediaPublishingPlans.Include(p=>p.MediaRequest).Where(p=>ids.Contains(p.MediaRequestId)&&(!termId.HasValue||p.MediaRequest.TermId==termId)).OrderBy(p=>p.PlannedAt).Take(200).ToListAsync(ct));
 }
 public async Task<IActionResult> Albums(CancellationToken ct) {
  var eventIds=access.VisibleEvents().Select(e=>e.Id);var terms=db.Memberships.Where(m=>m.UserId==access.UserId&&m.Committee.IsMedia).Select(m=>m.TermId);
  await OptionsAsync(null,ct);var mediaManagedTerms=db.Memberships.Where(m=>m.UserId==access.UserId&&m.IsLeader&&m.Committee.IsMedia&&m.Committee.IsActive).Select(m=>m.TermId);ViewBag.Events=new SelectList(await db.Events.Where(e=>!e.IsArchived&&(access.IsBoard||eventIds.Contains(e.Id)||mediaManagedTerms.Contains(e.TermId))).Select(e=>new{e.Id,e.Title}).ToListAsync(ct),"Id","Title");return View(await db.MediaAlbums.Include(a=>a.Event).Where(a=>access.IsBoard||eventIds.Contains(a.EventId)||terms.Contains(a.Event.TermId)).OrderByDescending(a=>a.CreatedAt).Take(100).ToListAsync(ct));
 }
 [HttpPost] public async Task<IActionResult> AddAlbum(MediaAlbumInput input,CancellationToken ct) {if(!ModelState.IsValid)return BadRequest();var id=await operations.AddAlbumAsync(input,ct);return RedirectToAction(nameof(Album),new{id});}
 public async Task<IActionResult> Album(Guid id,CancellationToken ct) {
  var x=await permissions.RequireAlbumAsync(id,false,ct);await db.MediaAlbumItems.Where(i=>i.AlbumId==id).LoadAsync(ct);
  var write=false;try{await permissions.RequireAlbumAsync(id,true,ct);write=true;}catch(AccessDeniedException){}catch(SAUYMT.Domain.Common.BusinessRuleException){}
  ViewBag.CanManage=write;
  var ids=x.Items.Select(i=>i.Id).ToArray();var itemFiles=new Dictionary<Guid,List<Document>>();foreach(var itemId in ids)itemFiles[itemId]=await db.Documents.Where(d=>EF.Property<Guid?>(d,"MediaAlbumItemId")==itemId).ToListAsync(ct);ViewBag.ItemDocuments=itemFiles;return View(x);
 }
 [HttpPost] public async Task<IActionResult> AddAlbumItem(MediaAlbumItemInput input,CancellationToken ct) {if(!ModelState.IsValid)return BadRequest();await operations.AddAlbumItemAsync(input,ct);return RedirectToAction(nameof(Album),new{id=input.AlbumId});}
}
public sealed record MediaBoardMove(Guid Id,Guid Version,MediaStage Next);



