using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Domain.Competitions;
namespace SAUYMT.Application.Competitions;
public sealed record CompetitionDashboard(int Researching,int ApplicationsOpen,int PendingEvaluation,int Approved,int Teams,int Recruiting,int Preparing,int Submitted,int Finalists,int Awards,int OpenTasks,int OverdueTasks,List<Competition> Upcoming);
public sealed record CompetitionOpeningCard(Guid Id,Guid TeamId,string TeamName,string CompetitionTitle,string Role,string Skills,string Description,int Seats,int Accepted,DateTimeOffset? Deadline);
public sealed class CompetitionQueries(ICompetitionDbContext db,CompetitionAccess permissions,IClubAccess access,TimeProvider clock)
{
    public IQueryable<Competition> Filter(CompetitionFilter filter)
    {
        var q=permissions.Competitions().Where(x=>x.IsArchived==filter.Archived);
        if(filter.TermId.HasValue)q=q.Where(x=>x.TermId==filter.TermId);if(filter.CategoryId.HasValue)q=q.Where(x=>x.CategoryId==filter.CategoryId);if(filter.Status.HasValue)q=q.Where(x=>x.Status==filter.Status);if(filter.OwnerId.HasValue)q=q.Where(x=>x.ResearchOwnerId==filter.OwnerId);
        if(!string.IsNullOrWhiteSpace(filter.Q)){var text=filter.Q.Trim().ToUpperInvariant();q=q.Where(x=>x.Title.ToUpper().Contains(text)||x.Organizer.ToUpper().Contains(text));}
        if(filter.From.HasValue){var from=ClubTime.ToUtc(filter.From.Value);q=q.Where(x=>x.ApplicationDeadline>=from);}if(filter.To.HasValue){var to=ClubTime.ToUtc(filter.To.Value);q=q.Where(x=>x.ApplicationDeadline<=to);}return q;
    }
    public async Task<CompetitionDashboard> DashboardAsync(CompetitionFilter filter,CancellationToken ct=default)
    {
        await permissions.RequireActiveAsync(ct);var q=Filter(filter);var ids=q.Select(x=>x.Id);var teams=permissions.Teams().Where(x=>!x.IsArchived&&ids.Contains(x.CompetitionId));var now=clock.GetUtcNow();
        // Count the shared task records once, under the same filtered competition/team scope.
        var tasks=access.VisibleWork().Where(x=>!x.IsArchived&&x.Status!=Domain.Tasks.WorkStatus.Completed&&x.Status!=Domain.Tasks.WorkStatus.Cancelled&&((x.CompetitionId.HasValue&&ids.Contains(x.CompetitionId.Value))||(x.CompetitionTeamId.HasValue&&teams.Any(t=>t.Id==x.CompetitionTeamId.Value))));if(filter.TermId.HasValue)tasks=tasks.Where(x=>x.TermId==filter.TermId);
        return new(await q.CountAsync(x=>x.Status==CompetitionStatus.Researching||x.Status==CompetitionStatus.Discovered,ct),await q.CountAsync(x=>x.ApplicationOpensAt<=now&&x.ApplicationDeadline>=now,ct),await q.CountAsync(x=>x.Status==CompetitionStatus.PendingEvaluation||x.Status==CompetitionStatus.Recommended,ct),await q.CountAsync(x=>x.Status==CompetitionStatus.Approved,ct),await teams.CountAsync(ct),await db.CompetitionTeamOpenings.CountAsync(x=>teams.Any(t=>t.Id==x.TeamId)&&x.Status==TeamOpeningStatus.Open&&(x.Deadline==null||x.Deadline>=now),ct),await teams.CountAsync(x=>x.Registration.Status<=TeamRegistrationStatus.Preparing,ct),await teams.CountAsync(x=>x.Registration.Status>=TeamRegistrationStatus.Submitted&&x.Registration.Status<=TeamRegistrationStatus.Completed,ct),await teams.CountAsync(x=>x.Registration.Status==TeamRegistrationStatus.Finalist,ct),await teams.CountAsync(x=>x.Registration.ResultVerified&&x.Registration.Award!="",ct),await tasks.CountAsync(ct),await tasks.CountAsync(x=>x.DueAt<now,ct),await q.Where(x=>x.ApplicationDeadline>=now).OrderBy(x=>x.ApplicationDeadline).Take(10).ToListAsync(ct));
    }
    public async Task<List<CompetitionOpeningCard>> OpeningsAsync(string? q,Guid? termId,int page,CancellationToken ct=default)
    {
        await permissions.RequireActiveAsync(ct);var now=clock.GetUtcNow();var query=db.CompetitionTeamOpenings.Where(x=>x.Status==TeamOpeningStatus.Open&&(x.Deadline==null||x.Deadline>=now)&&!x.Team.IsArchived&&!x.Team.Competition.IsArchived&&!x.Team.Competition.Term.IsArchived&&x.Team.Competition.Committee.IsActive);
        if(termId.HasValue)query=query.Where(x=>x.Team.TermId==termId);if(!string.IsNullOrWhiteSpace(q)){var text=q.ToUpperInvariant();query=query.Where(x=>x.Role.ToUpper().Contains(text)||x.Skills.ToUpper().Contains(text)||x.Team.Name.ToUpper().Contains(text));}
        return await query.OrderBy(x=>x.Deadline).ThenBy(x=>x.Id).Skip((Math.Max(1,page)-1)*20).Take(20).Select(x=>new CompetitionOpeningCard(x.Id,x.TeamId,x.Team.Name,x.Team.Competition.Title,x.Role,x.Skills,x.Description,x.Seats,x.Applications.Count(a=>a.Status==TeamApplicationStatus.Accepted),x.Deadline)).ToListAsync(ct);
    }
}