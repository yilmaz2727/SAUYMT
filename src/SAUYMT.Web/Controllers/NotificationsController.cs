using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.Web.Controllers;

public sealed class NotificationsController(ClubDbContext db, IClubAccess access) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await db.Notifications.Where(x => x.UserId == access.UserId).OrderBy(x => x.IsRead).ThenByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct));
    public async Task<IActionResult> Count(CancellationToken ct) => Json(new { count = await db.Notifications.CountAsync(x => x.UserId == access.UserId && !x.IsRead, ct) });
    [HttpPost] public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == access.UserId, ct); if (n is null) return NotFound();
        n.IsRead = true; await db.SaveChangesAsync(ct); return LocalRedirect(Url.IsLocalUrl(n.Link) ? n.Link : "/");
    }
}
