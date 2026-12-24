using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Application.Integration;

namespace SAUYMT.Web.Controllers;

public sealed class HomeController(ClubDbContext db, IClubAccess access, TimeProvider clock,SponsorshipQueries sponsors,IEnumerable<IPhase3CalendarFeed> phase3Calendars) : Controller
{
    public async Task<IActionResult> Index(Guid? termId, CancellationToken ct)
    {
        var term = termId.HasValue ? await db.Terms.SingleOrDefaultAsync(x => x.Id == termId, ct) : await db.Terms.FirstOrDefaultAsync(x => x.IsActive, ct);
        var now = clock.GetUtcNow();
        var events = access.VisibleEvents().Where(x => !x.IsArchived && x.TermId == (term == null ? Guid.Empty : term.Id));
        var tasks = access.VisibleWork().Where(x => !x.IsArchived && x.TermId == (term == null ? Guid.Empty : term.Id));
        var open = tasks.Where(x => x.Status != WorkStatus.Completed && x.Status != WorkStatus.Cancelled);
        var profile = await db.Members.SingleAsync(x => x.Id == access.UserId, ct);
        var visibleIds = events.Select(x => x.Id).Union(tasks.Select(x => x.Id));
        var model = new DashboardModel
        {
            Name = profile.FirstName, Term = term,
            EventCount = await events.CountAsync(x => x.EndsAt >= now && x.Status != EventStatus.Cancelled && x.Status != EventStatus.Completed, ct),
            PendingTasks = await open.CountAsync(ct), OverdueTasks = await open.CountAsync(x => x.DueAt < now, ct),
            MemberCount = access.IsBoard ? await db.Members.CountAsync(x => x.IsActive, ct) : await db.Memberships.Where(x => x.TermId == (term == null ? Guid.Empty : term.Id) && x.User.IsActive && db.Memberships.Any(m => m.UserId == access.UserId && m.CommitteeId == x.CommitteeId && m.TermId == x.TermId)).Select(x => x.UserId).Distinct().CountAsync(ct),
            UpcomingEvents = await events.Include(x => x.Committee).Include(x => x.Checklist).Where(x => x.EndsAt >= now && x.Status != EventStatus.Cancelled).OrderBy(x => x.StartsAt).Take(3).ToListAsync(ct),
            MyTasks = await open.Include(x => x.Committee).Where(x => x.Assignments.Any(a => a.UserId == access.UserId)).OrderBy(x => x.DueAt).Take(5).ToListAsync(ct),
            Announcements = await db.Announcements.Where(x => x.TermId == (term == null ? Guid.Empty : term.Id)).OrderByDescending(x => x.CreatedAt).Take(3).ToListAsync(ct),
            Activities = await db.AuditLogs.Where(x => visibleIds.Contains(x.EntityId)).OrderByDescending(x => x.OccurredAt).Take(5).ToListAsync(ct)
        };
        model.Workload = await tasks.GroupBy(x => new { x.Committee.Name, x.Committee.Color }).Select(g => new CommitteeLoad(g.Key.Name, g.Key.Color, g.Count(x => x.Status != WorkStatus.Completed && x.Status != WorkStatus.Cancelled), g.Count())).ToListAsync(ct);
        ViewBag.Terms = await db.Terms.OrderByDescending(x => x.StartsOn).ToListAsync(ct);
        return View(model);
    }
    public async Task<IActionResult> Calendar(Guid? termId,CancellationToken ct)
    {ViewBag.Terms=await db.Terms.OrderByDescending(x=>x.StartsOn).ToListAsync(ct);ViewBag.TermId=termId;return View();}
    [AllowAnonymous] public IActionResult Error() { Response.StatusCode = 500; return View("Failure", new FailureModel("İşlem tamamlanamadı. Lütfen daha sonra tekrar deneyin.", Activity.Current?.Id ?? HttpContext.TraceIdentifier)); }
    public async Task<IActionResult> CalendarData(DateTimeOffset start, DateTimeOffset end, Guid? termId, CancellationToken ct)
    {
        if (end <= start || end - start > TimeSpan.FromDays(100)) return BadRequest();
        var events = await access.VisibleEvents().Where(x => !x.IsArchived && x.Status != EventStatus.Cancelled && x.StartsAt < end.ToUniversalTime() && x.EndsAt > start.ToUniversalTime() && (!termId.HasValue || x.TermId == termId))
            .Select(x => new { title = x.Title, start = x.StartsAt, end = x.EndsAt, url = "/Events/Details/" + x.Id, color = x.Committee.Color }).ToListAsync(ct);
        var tasks = await access.VisibleWork().Where(x => !x.IsArchived && x.Status != WorkStatus.Completed && x.Status != WorkStatus.Cancelled && x.DueAt >= start.ToUniversalTime() && x.DueAt < end.ToUniversalTime() && (!termId.HasValue || x.TermId == termId))
            .Select(x => new { title = "Görev · " + x.Title, start = x.DueAt, end = x.DueAt, url = "/Work/Details/" + x.Id, color = x.SponsorshipOpportunityId!=null||x.SponsorshipRequestId!=null?"#8a64ac":"#bf8b30" }).ToListAsync(ct);
        var sponsorship=await sponsors.CalendarAsync(start.ToUniversalTime(),end.ToUniversalTime(),termId,ct);
        var entries=new List<object>();
        foreach(var feed in phase3Calendars)
            entries.AddRange((await feed.GetAsync(start.ToUniversalTime(),end.ToUniversalTime(),termId,ct)).Select(x=>new{title=x.Title,start=x.Start,end=x.End,url=x.Url,color=x.Color}));
        return Json(events.Cast<object>().Concat(tasks).Concat(sponsorship).Concat(entries));
    }
}
