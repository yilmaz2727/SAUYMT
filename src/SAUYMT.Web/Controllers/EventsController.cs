using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Events;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Authorization;
using SAUYMT.Web.Models;
using SAUYMT.Application.Sponsorship;

namespace SAUYMT.Web.Controllers;

public sealed class EventsController(ClubDbContext database, IClubAccess permissions, ClubOperations operations, IAuthorizationService authorization,SponsorshipQueries sponsors) : OperationControllerBase(database, permissions)
{
    public async Task<IActionResult> Index(string? q, Guid? termId, int page = 1, bool archived = false, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var query = access.VisibleEvents().AsNoTracking().Include(x => x.Committee).Include(x => x.Checklist).Include(x => x.Term).Where(x => x.IsArchived == archived);
        if (termId.HasValue) query = query.Where(x => x.TermId == termId);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.ToLower().Contains(q.ToLower()));
        ViewBag.Terms = await db.Terms.OrderByDescending(x => x.StartsOn).ToListAsync(ct); ViewBag.TermId = termId; ViewBag.Archived = archived;
        return View(new PagedList<ClubEvent>(await query.OrderBy(x => x.StartsAt).Skip((page - 1) * 20).Take(20).ToListAsync(ct), page, await query.CountAsync(ct), q));
    }
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var entity = await db.Events.Include(x => x.Committee).Include(x => x.Term).Include(x => x.Responsible).Include(x => x.Checklist).ThenInclude(x => x.Responsible).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (!(await authorization.AuthorizeAsync(User, new CommitteeResource(entity.CommitteeId, entity.TermId), "Committee.Read")).Succeeded) return Forbid();
        ViewBag.CanManage = !entity.IsArchived && !entity.Term.IsArchived && await access.CanAccessAsync(entity.CommitteeId, entity.TermId, true, ct);
        ViewBag.Sponsorship=await sponsors.EventSummaryAsync(id,ct);
        ViewBag.SponsorObligations=await sponsors.EventObligationsAsync(id,ct);
        ViewBag.EventMedia=await db.MediaRequests.Where(x=>x.EventId==id&&!x.IsArchived).Select(x=>new EventMediaSummary(x.Id,x.Title,x.ContentType,x.Stage,x.DueAt,x.ApprovedVersionId!=null,x.PublishingPlans.Count(p=>p.Status==Domain.Media.PublishingStatus.Published))).ToListAsync(ct);
        ViewBag.MediaAlbums=await db.MediaAlbums.Where(x=>x.EventId==id&&!x.IsArchived).OrderBy(x=>x.Title).ToListAsync(ct);
        return View(entity);
    }
    public async Task<IActionResult> Edit(Guid? id, CancellationToken ct)
    {
        var input = new EventInput { TermId = await db.Terms.Where(x => x.IsActive).Select(x => x.Id).FirstOrDefaultAsync(ct) };
        if (id.HasValue)
        {
            var e = await db.Events.SingleOrDefaultAsync(x => x.Id == id, ct); if (e is null) return NotFound();
            await access.RequireAsync(e.CommitteeId, e.TermId, true, ct);
            input = new() { Id = e.Id, Version = e.Version, Title = e.Title, Description = e.Description, CommitteeId = e.CommitteeId, TermId = e.TermId, Type = e.Type, Location = e.Location, OnlineUrl = e.OnlineUrl, StartsAt = ClubTime.Local(e.StartsAt), EndsAt = ClubTime.Local(e.EndsAt), ResponsibleId = e.ResponsibleId, ExpectedParticipants = e.ExpectedParticipants, EstimatedBudget = e.EstimatedBudget, Status = e.Status };
        }
        await LoadOptionsAsync(ct); return View(input);
    }
    [HttpPost] public async Task<IActionResult> Edit(EventInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) { await LoadOptionsAsync(ct); return View(input); }
        var id = await operations.SaveEventAsync(input, ct); TempData["Success"] = "Etkinlik kaydedildi."; return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost] public async Task<IActionResult> Archive(Guid id, Guid version, CancellationToken ct) { await operations.ArchiveEventAsync(id, version, ct); TempData["Success"] = "Etkinlik arşivlendi."; return RedirectToAction(nameof(Index)); }
    public async Task<IActionResult> Checklist(Guid eventId, Guid? id, CancellationToken ct)
    {
        var e = await db.Events.SingleOrDefaultAsync(x => x.Id == eventId, ct); if (e is null) return NotFound();
        await access.RequireAsync(e.CommitteeId, e.TermId, true, ct);
        var input = new ChecklistInput { EventId = eventId };
        if (id.HasValue)
        {
            var x = await db.ChecklistItems.SingleOrDefaultAsync(x => x.Id == id && x.EventId == eventId, ct); if (x is null) return NotFound();
            input = new() { Id = x.Id, EventId = eventId, Version = x.Version, Title = x.Title, Description = x.Description, ResponsibleId = x.ResponsibleId, DueAt = x.DueAt.HasValue ? ClubTime.Local(x.DueAt.Value) : null, IsRequired = x.IsRequired, Status = x.Status };
        }
        await LoadOptionsAsync(ct); return View(input);
    }
    [HttpPost] public async Task<IActionResult> Checklist(ChecklistInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) { await LoadOptionsAsync(ct); return View(input); }
        await operations.SaveChecklistAsync(input, ct); TempData["Success"] = "Kontrol maddesi kaydedildi."; return RedirectToAction(nameof(Details), new { id = input.EventId });
    }
}
