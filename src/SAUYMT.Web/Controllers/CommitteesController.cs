using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Controllers;

public sealed class CommitteesController(ClubDbContext db, IClubAccess access) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var query = db.Committees.AsNoTracking();
        if (!access.IsBoard) query = query.Where(x => db.Memberships.Any(m => m.UserId == access.UserId && m.CommitteeId == x.Id));
        return View(await query.OrderBy(x => x.Name).ToListAsync(ct));
    }
    public async Task<IActionResult> Details(Guid id, Guid? termId, CancellationToken ct)
    {
        var term = termId ?? await db.Terms.Where(x => x.IsActive).Select(x => x.Id).FirstOrDefaultAsync(ct);
        await access.RequireAsync(id, term, false, ct);
        var committee = await db.Committees.SingleOrDefaultAsync(x => x.Id == id, ct); if (committee is null) return NotFound();
        ViewBag.Memberships = await db.Memberships.Include(x => x.User).Where(x => x.CommitteeId == id && x.TermId == term).OrderByDescending(x => x.IsLeader).ToListAsync(ct);
        ViewBag.Terms = new SelectList(await db.Terms.OrderByDescending(x => x.StartsOn).ToListAsync(ct), "Id", "Name", term);
        ViewBag.TermId = term; ViewBag.Archived = await db.Terms.Where(x => x.Id == term).Select(x => x.IsArchived).FirstOrDefaultAsync(ct);
        if (access.IsBoard) ViewBag.Users = new SelectList(await db.Members.Where(x => x.IsActive).OrderBy(x => x.FirstName).ToListAsync(ct), "Id", "FullName");
        ViewBag.OpenTasks = await access.VisibleWork().CountAsync(x => x.CommitteeId == id && x.TermId == term && !x.IsArchived && x.Status != Domain.Tasks.WorkStatus.Completed && x.Status != Domain.Tasks.WorkStatus.Cancelled, ct);
        ViewBag.EventCount = await access.VisibleEvents().CountAsync(x => x.CommitteeId == id && x.TermId == term && !x.IsArchived, ct);
        return View(committee);
    }
    [Authorize(Policy = "Board")] public async Task<IActionResult> Edit(Guid? id, CancellationToken ct)
    {
        if (!id.HasValue) return View(new CommitteeInput());
        var x = await db.Committees.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return NotFound();
        return View(new CommitteeInput { Id = x.Id, Version = x.Version, Name = x.Name, Description = x.Description, Color = x.Color, IsActive = x.IsActive, IsSponsorship = x.IsSponsorship, IsCompetition=x.IsCompetition, IsMedia=x.IsMedia });
    }
    [HttpPost, Authorize(Policy = "Board")] public async Task<IActionResult> Edit(CommitteeInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(input);
        var entity = input.Id == Guid.Empty ? new Committee() : await db.Committees.SingleAsync(x => x.Id == input.Id, ct);
        if (input.Id == Guid.Empty) db.Committees.Add(entity); else ClubOperations.MatchVersion(entity, input.Version);
        if(input.IsSponsorship&&await db.Committees.AnyAsync(x=>x.IsSponsorship&&x.Id!=entity.Id,ct))throw new BusinessRuleException("Önce mevcut sponsorluk biriminin işaretini kaldırın. Tek bir yönlendirme komitesi seçilebilir.");
        entity.IsSponsorship=input.IsSponsorship;
        if(input.IsCompetition&&await db.Committees.AnyAsync(x=>x.IsCompetition&&x.Id!=entity.Id,ct))throw new BusinessRuleException("Önce mevcut yarışma biriminin işaretini kaldırın.");
        if(input.IsMedia&&await db.Committees.AnyAsync(x=>x.IsMedia&&x.Id!=entity.Id,ct))throw new BusinessRuleException("Önce mevcut medya biriminin işaretini kaldırın.");
        entity.IsCompetition=input.IsCompetition; entity.IsMedia=input.IsMedia;
        entity.Name = input.Name.Trim(); entity.Description = input.Description?.Trim() ?? ""; entity.Color = input.Color; entity.IsActive = input.IsActive;
        await db.SaveChangesAsync(ct); TempData["Success"] = "Komite kaydedildi."; return RedirectToAction(nameof(Index));
    }
    [HttpPost, Authorize(Policy = "Board")] public async Task<IActionResult> Assign(Guid committeeId, Guid termId, Guid userId, bool isLeader, CancellationToken ct)
    {
        if (!await db.Terms.AnyAsync(x => x.Id == termId && !x.IsArchived, ct) || !await db.Committees.AnyAsync(x => x.Id == committeeId && x.IsActive, ct) || !await db.Members.AnyAsync(x => x.Id == userId && x.IsActive, ct)) throw new BusinessRuleException("Dönem, komite ve üye aktif olmalıdır.");
        var membership = await db.Memberships.SingleOrDefaultAsync(x => x.UserId == userId && x.TermId == termId && x.CommitteeId == committeeId, ct);
        if (membership is null) db.Memberships.Add(new() { CommitteeId = committeeId, TermId = termId, UserId = userId, IsLeader = isLeader });
        else membership.IsLeader = isLeader;
        await db.SaveChangesAsync(ct); TempData["Success"] = "Üyelik ve komite sorumluluğu güncellendi.";
        return RedirectToAction(nameof(Details), new { id = committeeId, termId });
    }
    [HttpPost, Authorize(Policy = "Board")] public async Task<IActionResult> RemoveMembership(Guid id, Guid version, CancellationToken ct)
    {
        var m = await db.Memberships.Include(x => x.Term).SingleAsync(x => x.Id == id, ct);
        if (m.Term.IsArchived) throw new BusinessRuleException("Arşivlenmiş dönem üyelikleri değiştirilemez.");
        ClubOperations.MatchVersion(m, version);
        if (await db.Events.AnyAsync(x => x.ResponsibleId == m.UserId && x.CommitteeId == m.CommitteeId && x.TermId == m.TermId && !x.IsArchived, ct) || await db.WorkItems.AnyAsync(x => x.CommitteeId == m.CommitteeId && x.TermId == m.TermId && !x.IsArchived && x.Assignments.Any(a => a.UserId == m.UserId), ct))
            throw new BusinessRuleException("Üyeyi çıkarmadan önce etkinlik ve görev sorumluluklarını devredin veya ilgili kayıtları arşivleyin.");
        db.Memberships.Remove(m); await db.SaveChangesAsync(ct); return RedirectToAction(nameof(Details), new { id = m.CommitteeId, termId = m.TermId });
    }
}
