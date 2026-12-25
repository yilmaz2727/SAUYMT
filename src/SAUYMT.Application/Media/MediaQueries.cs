using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Domain.Media;
namespace SAUYMT.Application.Media;
public sealed record MediaDashboard(int New,int Unassigned,int Designing,int PendingReview,int Revision,int Approved,int Upcoming,int Overdue,int SponsorObligations,List<MediaWorkload> Workload,List<MediaRequest> Recent);
public sealed record MediaWorkload(string Name,int Count);
public sealed class MediaQueries(IMediaDbContext db,MediaAccess permissions,TimeProvider clock)
{
 public async Task<List<Guid>> VisibleIdsAsync(CancellationToken ct=default) {
  var ids=await permissions.Requests().Select(x=>x.Id).ToListAsync(ct);var visible=new List<Guid>();
  foreach(var id in ids)try {await permissions.RequireRequestAsync(id,false,ct);visible.Add(id);}catch(AccessDeniedException){}
  return visible;
 }
 public async Task<IQueryable<MediaRequest>> FilterAsync(MediaFilter filter,CancellationToken ct=default) {
  var ids=await VisibleIdsAsync(ct);var q=db.MediaRequests.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.IsArchived==filter.Archived);
  if(filter.TermId.HasValue)q=q.Where(x=>x.TermId==filter.TermId);
  if(filter.Stage.HasValue)q=q.Where(x=>x.Stage==filter.Stage);
  if(filter.ContentType.HasValue)q=q.Where(x=>x.ContentType==filter.ContentType);
  if(filter.ResponsibleId.HasValue)q=q.Where(x=>x.Assignments.Any(a=>a.UserId==filter.ResponsibleId));
  if(!string.IsNullOrWhiteSpace(filter.Q)){var s=filter.Q.Trim().ToUpperInvariant();q=q.Where(x=>x.Title.ToUpper().Contains(s));}
  if(filter.From.HasValue){var from=ClubTime.ToUtc(filter.From.Value);q=q.Where(x=>x.DueAt>=from);}
  if(filter.To.HasValue){var to=ClubTime.ToUtc(filter.To.Value);q=q.Where(x=>x.DueAt<=to);}
  return q;
 }
 public async Task<MediaDashboard> DashboardAsync(MediaFilter filter,CancellationToken ct=default) {
  var q=await FilterAsync(filter,ct);var now=clock.GetUtcNow();var soon=now.AddDays(7);var ids=q.Select(x=>x.Id);
  var loads=await db.MediaRequestAssignments.Where(a=>ids.Contains(a.MediaRequestId)&&a.MediaRequest.Stage!=MediaStage.Published&&a.MediaRequest.Stage!=MediaStage.Cancelled)
   .GroupBy(a=>new{a.UserId,a.User.FirstName,a.User.LastName}).Select(g=>new MediaWorkload(g.Key.FirstName+" "+g.Key.LastName,g.Count())).ToListAsync(ct);
  return new(await q.CountAsync(x=>x.Stage==MediaStage.New,ct),await q.CountAsync(x=>!x.Assignments.Any(),ct),
   await q.CountAsync(x=>x.Stage==MediaStage.Designing||x.Stage==MediaStage.Assigned,ct),await q.CountAsync(x=>x.Stage==MediaStage.PendingReview,ct),
   await q.CountAsync(x=>x.Stage==MediaStage.Revision,ct),await q.CountAsync(x=>x.Stage==MediaStage.Approved,ct),
   await db.MediaPublishingPlans.CountAsync(p=>ids.Contains(p.MediaRequestId)&&p.PlannedAt>=now&&p.PlannedAt<=soon&&p.Status!=PublishingStatus.Published&&p.Status!=PublishingStatus.Cancelled,ct),
   await q.CountAsync(x=>x.DueAt<now&&x.Stage!=MediaStage.Published&&x.Stage!=MediaStage.Cancelled,ct),
   await q.CountAsync(x=>x.SponsorObligationId!=null,ct),loads,await q.OrderByDescending(x=>x.CreatedAt).Take(10).ToListAsync(ct));
 }
}

