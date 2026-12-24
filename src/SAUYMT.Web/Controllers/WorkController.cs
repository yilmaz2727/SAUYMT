using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Authorization;
using SAUYMT.Web.Models;
using SAUYMT.Application.Sponsorship;

namespace SAUYMT.Web.Controllers;

public sealed class WorkController(ClubDbContext database, IClubAccess permissions, ClubOperations operations, IAuthorizationService authorization) : OperationControllerBase(database, permissions)
{
    public async Task<IActionResult> Index(string? q, Guid? termId, bool mine = false, string mode = "list", int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var query = access.VisibleWork().AsNoTracking().Include(x => x.Committee).Include(x => x.Assignments).ThenInclude(x => x.User).Where(x => !x.IsArchived);
        if (termId.HasValue) query = query.Where(x => x.TermId == termId);
        if (mine) query = query.Where(x => x.Assignments.Any(a => a.UserId == access.UserId));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Title.ToLower().Contains(q.ToLower()));
        ViewBag.Mode = mode == "kanban" ? "kanban" : "list"; ViewBag.Mine = mine; ViewBag.TermId = termId;
        ViewBag.Terms = await db.Terms.OrderByDescending(x => x.StartsOn).ToListAsync(ct);
        return View(new PagedList<WorkItem>(await query.OrderBy(x => x.DueAt).Skip((page - 1) * 20).Take(20).ToListAsync(ct), page, await query.CountAsync(ct), q));
    }
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var e = await db.WorkItems.Include(x => x.Committee).Include(x => x.Term).Include(x => x.Event).Include(x => x.Assignments).ThenInclude(x => x.User).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return NotFound();
        if (!(await authorization.AuthorizeAsync(User, new CommitteeResource(e.CommitteeId, e.TermId), "Committee.Read")).Succeeded) return Forbid();
        await WorkReadGuard.RequireAsync(e,access,ct);
        var manage = !e.Term.IsArchived && !e.IsArchived && await access.CanAccessAsync(e.CommitteeId, e.TermId, true, ct);
        return View(new WorkDetailsModel { Work = e, CanManage = manage, CanChangeStatus = !e.Term.IsArchived && !e.IsArchived && (manage || e.Assignments.Any(x => x.UserId == access.UserId)), History = await db.WorkHistory.Where(x => x.WorkItemId == id).OrderByDescending(x => x.CreatedAt).ToListAsync(ct), Documents = await db.Documents.Where(x => x.WorkItemId == id).OrderByDescending(x => x.CreatedAt).ToListAsync(ct) });
    }
    public async Task<IActionResult> Edit(Guid? id, CancellationToken ct)
    {
        var input = new WorkInput { TermId = await db.Terms.Where(x => x.IsActive).Select(x => x.Id).FirstOrDefaultAsync(ct) };
        if (id.HasValue)
        {
            var e = await db.WorkItems.Include(x => x.Assignments).SingleOrDefaultAsync(x => x.Id == id, ct); if (e is null) return NotFound();
            await access.RequireAsync(e.CommitteeId, e.TermId, true, ct);
            input = new() { Id = e.Id, Version = e.Version, Title = e.Title, Description = e.Description, CommitteeId = e.CommitteeId, TermId = e.TermId, EventId = e.EventId, AssigneeIds = e.Assignments.Select(x => x.UserId).ToList(), Priority = e.Priority, DueAt = ClubTime.Local(e.DueAt) };
        }
        await LoadOptionsAsync(ct); return View(input);
    }
    [HttpPost] public async Task<IActionResult> Edit(WorkInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) { await LoadOptionsAsync(ct); return View(input); }
        var id = await operations.SaveWorkAsync(input, ct); TempData["Success"] = "Görev kaydedildi."; return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost] public async Task<IActionResult> ChangeStatus(Guid id, Guid version, WorkStatus status, CancellationToken ct) { await operations.ChangeWorkStatusAsync(id, version, status, ct); return RedirectToAction(nameof(Details), new { id }); }
    [HttpPost] public async Task<IActionResult> Archive(Guid id, Guid version, CancellationToken ct) { await operations.ArchiveWorkAsync(id, version, ct); return RedirectToAction(nameof(Index)); }
}
