using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.Web.Controllers;

public abstract class OperationControllerBase(ClubDbContext database, IClubAccess permissions) : Controller
{
    protected readonly ClubDbContext db = database;
    protected readonly IClubAccess access = permissions;
    protected async Task LoadOptionsAsync(CancellationToken ct)
    {
        var committees = db.Committees.Where(x => x.IsActive);
        if (!access.IsBoard) committees = committees.Where(c => db.Memberships.Any(m => m.UserId == access.UserId && m.CommitteeId == c.Id && m.IsLeader));
        ViewBag.Committees = new SelectList(await committees.OrderBy(x => x.Name).ToListAsync(ct), "Id", "Name");
        ViewBag.Terms = new SelectList(await db.Terms.Where(x => !x.IsArchived).OrderByDescending(x => x.IsActive).ThenByDescending(x => x.StartsOn).ToListAsync(ct), "Id", "Name");
        var memberships = db.Memberships.Where(x => x.User.IsActive && !x.Term.IsArchived);
        if (!access.IsBoard) memberships = memberships.Where(x => db.Memberships.Any(m => m.UserId == access.UserId && m.CommitteeId == x.CommitteeId && m.TermId == x.TermId && m.IsLeader));
        ViewBag.Members = new SelectList(await memberships.Select(x => new { x.UserId, Name = x.User.FirstName + " " + x.User.LastName }).Distinct().OrderBy(x => x.Name).ToListAsync(ct), "UserId", "Name");
        ViewBag.Events = new SelectList(await access.VisibleEvents().Where(x => !x.IsArchived && !x.Term.IsArchived).OrderBy(x => x.Title).Select(x => new { x.Id, x.Title }).ToListAsync(ct), "Id", "Title");
    }
}
