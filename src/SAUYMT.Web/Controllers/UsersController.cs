using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;
using SAUYMT.Infrastructure.Identity;
using SAUYMT.Infrastructure.Persistence;
using SAUYMT.Web.Models;

namespace SAUYMT.Web.Controllers;

[Authorize(Policy = "SuperAdmin")]
public sealed class UsersController(ClubDbContext db, UserManager<ApplicationUser> users, IClubAccess access) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var query = users.Users.AsNoTracking().Include(x => x.Profile).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Profile.FirstName.ToLower().Contains(q.ToLower()) || x.Profile.LastName.ToLower().Contains(q.ToLower()) || x.Email!.ToLower().Contains(q.ToLower()));
        return View(new PagedList<ApplicationUser>(await query.OrderBy(x => x.Profile.FirstName).Skip((page - 1) * 20).Take(20).ToListAsync(ct), page, await query.CountAsync(ct), q));
    }
    public async Task<IActionResult> Edit(Guid? id, CancellationToken ct)
    {
        if (!id.HasValue) return View(new UserInput());
        var x = await users.Users.Include(x => x.Profile).SingleOrDefaultAsync(x => x.Id == id, ct); if (x is null) return NotFound();
        var p = x.Profile;
        return View(new UserInput { Id = x.Id, Version = p.Version, FirstName = p.FirstName, LastName = p.LastName, StudentNumber = p.StudentNumber, Department = p.Department, Year = p.Year, ClubTitle = p.ClubTitle, IsActive = p.IsActive, Email = x.Email!, PhoneNumber = x.PhoneNumber, Role = (await users.GetRolesAsync(x)).FirstOrDefault() ?? ClubRoles.Member });
    }
    [HttpPost] public async Task<IActionResult> Edit(UserInput input, CancellationToken ct)
    {
        if (!ClubRoles.All.Contains(input.Role)) ModelState.AddModelError(nameof(input.Role), "Geçersiz rol.");
        if (input.Id == Guid.Empty && string.IsNullOrWhiteSpace(input.InitialPassword)) ModelState.AddModelError(nameof(input.InitialPassword), "İlk giriş parolası gereklidir.");
        if (input.Id == access.UserId && (!input.IsActive || input.Role != ClubRoles.SuperAdmin)) ModelState.AddModelError("", "Kendi yönetici erişiminizi kaldıramazsınız.");
        if (!ModelState.IsValid) return View(input);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var entity = input.Id == Guid.Empty ? new ApplicationUser { Id = Guid.NewGuid(), EmailConfirmed = true } : await users.Users.Include(x => x.Profile).SingleAsync(x => x.Id == input.Id, ct);
        if (input.Id == Guid.Empty) entity.Profile = new() { Id = entity.Id };
        else ClubOperations.MatchVersion(entity.Profile, input.Version);
        entity.Email = input.Email.Trim(); entity.UserName = input.Email.Trim(); entity.PhoneNumber = input.PhoneNumber;
        var p = entity.Profile;
        p.FirstName = input.FirstName.Trim(); p.LastName = input.LastName.Trim(); p.StudentNumber = input.StudentNumber.Trim();
        p.Department = input.Department?.Trim() ?? ""; p.Year = input.Year; p.ClubTitle = input.ClubTitle?.Trim() ?? "Üye"; p.IsActive = input.IsActive;
        var result = input.Id == Guid.Empty ? await users.CreateAsync(entity, input.InitialPassword!) : await users.UpdateAsync(entity);
        if (!result.Succeeded) { foreach (var error in result.Errors) ModelState.AddModelError("", error.Description); await tx.RollbackAsync(ct); return View(input); }
        var existing = await users.GetRolesAsync(entity);
        if (existing.Count != 1 || existing[0] != input.Role)
        {
            DatabaseInitializer.Check(await users.RemoveFromRolesAsync(entity, existing));
            DatabaseInitializer.Check(await users.AddToRoleAsync(entity, input.Role));
        }
        DatabaseInitializer.Check(await users.UpdateSecurityStampAsync(entity));
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        TempData["Success"] = "Kullanıcı kaydedildi. Rol değişiklikleri mevcut oturumları sonlandırır.";
        return RedirectToAction(nameof(Index));
    }
}
