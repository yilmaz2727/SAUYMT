using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Controllers;

[Authorize(Policy = "Board")]
public sealed class TermsController(ClubDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await db.Terms.OrderByDescending(x => x.StartsOn).ToListAsync(ct));
    public async Task<IActionResult> Edit(Guid? id, CancellationToken ct)
    {
        if (!id.HasValue) return View(new TermInput());
        var x = await db.Terms.SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return NotFound();
        return View(new TermInput { Id = x.Id, Version = x.Version, Name = x.Name, StartsOn = x.StartsOn, EndsOn = x.EndsOn, IsActive = x.IsActive, IsArchived = x.IsArchived });
    }
    [HttpPost] public async Task<IActionResult> Edit(TermInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(input);
        if (input.EndsOn <= input.StartsOn || input.IsActive && input.IsArchived) throw new BusinessRuleException("Dönem tarihlerini ve arşiv durumunu kontrol edin.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var entity = input.Id == Guid.Empty ? new AcademicTerm() : await db.Terms.SingleAsync(x => x.Id == input.Id, ct);
        if (input.Id != Guid.Empty) ClubOperations.MatchVersion(entity, input.Version);
        if (input.IsActive)
        {
            var active = await db.Terms.Where(x => x.IsActive && x.Id != entity.Id).ToListAsync(ct);
            foreach (var term in active) term.IsActive = false;
            await db.SaveChangesAsync(ct);
        }
        if (input.Id == Guid.Empty) db.Terms.Add(entity);
        entity.Name = input.Name.Trim(); entity.StartsOn = input.StartsOn; entity.EndsOn = input.EndsOn; entity.IsActive = input.IsActive; entity.IsArchived = input.IsArchived;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); TempData["Success"] = "Akademik dönem kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
