using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Infrastructure.Authorization;

public sealed class BoardOptions
{
    public string[] Roles { get; set; } = [ClubRoles.President, ClubRoles.VicePresident];
}

public sealed class ClubAccess(IClubDbContext db, IUserContext current, IOptions<BoardOptions> options) : IClubAccess
{
    public Guid UserId => current.UserId ?? throw new AccessDeniedException();
    public bool IsSuperAdmin => current.IsInRole(ClubRoles.SuperAdmin);
    public bool IsBoard => IsSuperAdmin || options.Value.Roles.Any(current.IsInRole);
    public async Task<bool> CanAccessAsync(Guid committeeId, Guid termId, bool manage, CancellationToken ct = default)
    {
        if (!current.UserId.HasValue || !await db.Members.AnyAsync(x => x.Id == UserId && x.IsActive, ct)) return false;
        if (IsBoard) return true;
        return await db.Memberships.AnyAsync(x => x.UserId == UserId && x.CommitteeId == committeeId && x.TermId == termId && (!manage || x.IsLeader), ct);
    }
    public async Task RequireAsync(Guid committeeId, Guid termId, bool manage, CancellationToken ct = default)
    {
        if (!await CanAccessAsync(committeeId, termId, manage, ct)) throw new AccessDeniedException();
    }
    public IQueryable<CommitteeMembership> VisibleMemberships() => db.Memberships.Where(x => x.UserId == UserId);
    public IQueryable<ClubEvent> VisibleEvents() => IsBoard ? db.Events : db.Events.Where(e => db.Memberships.Any(m => m.UserId == UserId && m.CommitteeId == e.CommitteeId && m.TermId == e.TermId));
    public IQueryable<WorkItem> VisibleWork() => db.WorkItems.Where(e => db.Members.Any(u=>u.Id==UserId&&u.IsActive) && (IsBoard ||
        (e.CompetitionTeamId!=null && (e.CompetitionTeam!.CaptainId==UserId||e.CompetitionTeam.Members.Any(m=>m.UserId==UserId&&m.IsActive))) ||
        db.Memberships.Any(m => m.UserId == UserId && m.CommitteeId == e.CommitteeId && m.TermId == e.TermId &&
          ((e.SponsorshipRequestId==null&&e.SponsorshipOpportunityId==null&&e.MediaRequestId==null)||m.IsLeader||e.Assignments.Any(a=>a.UserId==UserId)))));
}
