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
using SAUYMT.Application.Integration;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SAUYMT.Web.Controllers;

public sealed class WorkController(ClubDbContext database, IClubAccess permissions, ClubOperations operations, Phase3WorkAccess workAccess) : OperationControllerBase(database, permissions)
{
    public async Task<IActionResult> Index(string? q, Guid? termId, bool mine = false, string mode = "list", int page = 1, CancellationToken ct = default,Guid? competitionId=null,Guid? competitionTeamId=null,Guid? mediaRequestId=null)
    {
        page = Math.Max(1, page);
        var query = access.VisibleWork().AsNoTracking().Include(x => x.Committee).Include(x => x.Assignments).ThenInclude(x => x.User).Where(x => !x.IsArchived);
        if (termId.HasValue) query = query.Where(x => x.TermId == termId);
        if(competitionId.HasValue)query=query.Where(x=>x.CompetitionId==competitionId);
        if(competitionTeamId.HasValue)query=query.Where(x=>x.CompetitionTeamId==competitionTeamId);
        if(mediaRequestId.HasValue)query=query.Where(x=>x.MediaRequestId==mediaRequestId);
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
        await workAccess.RequireReadAsync(e,ct);
        var manage = !e.Term.IsArchived && !e.IsArchived && await workAccess.CanManageAsync(e,ct);
        return View(new WorkDetailsModel { Work = e, CanManage = manage, CanChangeStatus = !e.Term.IsArchived && !e.IsArchived && (manage || e.Assignments.Any(x => x.UserId == access.UserId)), History = await db.WorkHistory.Where(x => x.WorkItemId == id).OrderByDescending(x => x.CreatedAt).ToListAsync(ct), Documents = await db.Documents.Where(x => x.WorkItemId == id).OrderByDescending(x => x.CreatedAt).ToListAsync(ct) });
    }
    public async Task<IActionResult> Edit(Guid? id, CancellationToken ct,Guid? competitionId=null,Guid? competitionTeamId=null,Guid? mediaRequestId=null)
    {
        var input = new WorkInput { TermId = await db.Terms.Where(x => x.IsActive).Select(x => x.Id).FirstOrDefaultAsync(ct) };
        if (id.HasValue)
        {
            var e = await db.WorkItems.Include(x => x.Assignments).SingleOrDefaultAsync(x => x.Id == id, ct); if (e is null) return NotFound();
            await workAccess.RequireManageAsync(e,ct);
            input = new() { Id = e.Id, Version = e.Version, Title = e.Title, Description = e.Description, CommitteeId = e.CommitteeId, TermId = e.TermId, EventId = e.EventId, CompetitionId=e.CompetitionId,CompetitionTeamId=e.CompetitionTeamId,MediaRequestId=e.MediaRequestId,AssigneeIds = e.Assignments.Select(x => x.UserId).ToList(), Priority = e.Priority, DueAt = ClubTime.Local(e.DueAt) };
        }
        else if(competitionId.HasValue||competitionTeamId.HasValue||mediaRequestId.HasValue)
        {
            Phase3SourceScope scope;
            if(competitionTeamId is {} t){var source=await db.CompetitionTeams.SingleAsync(x=>x.Id==t,ct);scope=new(source.CommitteeId,source.TermId,source.Name);}
            else if(competitionId is {} c){var source=await db.Competitions.SingleAsync(x=>x.Id==c,ct);scope=new(source.CommitteeId,source.TermId,source.Title);}
            else{var source=await db.MediaRequests.SingleAsync(x=>x.Id==mediaRequestId,ct);scope=new(source.CommitteeId,source.TermId,source.Title);}
            input.CompetitionId=competitionId;input.CompetitionTeamId=competitionTeamId;input.MediaRequestId=mediaRequestId;input.CommitteeId=scope.CommitteeId;input.TermId=scope.TermId;
            var candidate=new WorkItem{CommitteeId=input.CommitteeId,TermId=input.TermId,CompetitionId=competitionId,CompetitionTeamId=competitionTeamId,MediaRequestId=mediaRequestId};
            await workAccess.ValidateSourceAsync(candidate,competitionId,competitionTeamId,mediaRequestId,null,ct);await workAccess.RequireManageAsync(candidate,ct);
        }
        await LoadWorkOptionsAsync(input,ct); return View(input);
    }
    [HttpPost] public async Task<IActionResult> Edit(WorkInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) { await LoadWorkOptionsAsync(input,ct); return View(input); }
        var id = await operations.SaveWorkAsync(input, ct); TempData["Success"] = "Görev kaydedildi."; return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost] public async Task<IActionResult> ChangeStatus(Guid id, Guid version, WorkStatus status, CancellationToken ct) { await operations.ChangeWorkStatusAsync(id, version, status, ct); return RedirectToAction(nameof(Details), new { id }); }
    [HttpPost] public async Task<IActionResult> Archive(Guid id, Guid version, CancellationToken ct) { await operations.ArchiveWorkAsync(id, version, ct); return RedirectToAction(nameof(Index)); }
    private async Task LoadWorkOptionsAsync(WorkInput input,CancellationToken ct)
    {
        await LoadOptionsAsync(ct);
        if(input.CompetitionTeamId is {} teamId)
        {
            var team=await db.CompetitionTeams.Include(x=>x.Members).SingleAsync(x=>x.Id==teamId,ct);
            await workAccess.RequireManageAsync(new WorkItem{CompetitionTeamId=teamId,CommitteeId=team.CommitteeId,TermId=team.TermId},ct);
            ViewBag.Committees=new SelectList(await db.Committees.Where(x=>x.Id==team.CommitteeId).ToListAsync(ct),"Id","Name");
            ViewBag.Members=new SelectList(await db.Members.Where(x=>x.IsActive&&(x.Id==team.CaptainId||db.CompetitionTeamMembers.Any(m=>m.TeamId==teamId&&m.IsActive&&m.UserId==x.Id))).Select(x=>new{x.Id,Name=x.FirstName+" "+x.LastName}).ToListAsync(ct),"Id","Name");
        }
    }
}
