using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Competitions;
namespace SAUYMT.Application.Competitions;
public sealed class CompetitionAccess(ICompetitionDbContext db,IClubAccess access)
{
    public async Task RequireActiveAsync(CancellationToken ct=default) { if(!await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct))throw new AccessDeniedException(); }
    public IQueryable<Competition> Competitions()=>db.Competitions.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&(access.IsBoard||db.Memberships.Any(m=>m.UserId==access.UserId&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId)));
    public IQueryable<CompetitionTeam> Teams()=>db.CompetitionTeams.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&(access.IsBoard||x.CaptainId==access.UserId||x.Members.Any(m=>m.UserId==access.UserId&&m.IsActive)||db.Memberships.Any(m=>m.UserId==access.UserId&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId)));
    public async Task RequireScopeAsync(Guid committee,Guid term,bool manage,CancellationToken ct=default)
    {
        await RequireActiveAsync(ct);
        if(!await db.Committees.AnyAsync(x=>x.Id==committee&&x.IsCompetition,ct))throw new AccessDeniedException();
        await access.RequireAsync(committee,term,manage,ct);
    }
    public async Task OpenAsync(Guid committee,Guid term,CancellationToken ct=default) { if(!await db.Committees.AnyAsync(x=>x.Id==committee&&x.IsActive,ct)||!await db.Terms.AnyAsync(x=>x.Id==term&&!x.IsArchived,ct))throw new BusinessRuleException("Komite aktif, dönem arşivlenmemiş olmalıdır."); }
    public async Task<Competition> RequireCompetitionAsync(Guid id,bool manage,CancellationToken ct=default)
    {
        var x=await Competitions().Include(x=>x.Term).Include(x=>x.Committee).Include(x=>x.Category).Include(x=>x.ResearchOwner).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
        if(manage) { await RequireScopeAsync(x.CommitteeId,x.TermId,true,ct); await OpenAsync(x.CommitteeId,x.TermId,ct); if(x.IsArchived)throw new BusinessRuleException("Arşivlenmiş yarışma değiştirilemez."); }
        return x;
    }
    public async Task<bool> CanManageTeamAsync(CompetitionTeam team,CancellationToken ct=default)=>await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct)&&(team.CaptainId==access.UserId||await access.CanAccessAsync(team.CommitteeId,team.TermId,true,ct));
    public async Task<CompetitionTeam> RequireTeamAsync(Guid id,bool manage,CancellationToken ct=default)
    {
        var x=await Teams().Include(x=>x.Competition).ThenInclude(x=>x.Term).Include(x=>x.Captain).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
        if(manage) { if(!await CanManageTeamAsync(x,ct))throw new AccessDeniedException(); await OpenAsync(x.CommitteeId,x.TermId,ct); if(x.IsArchived||x.Competition.IsArchived)throw new BusinessRuleException("Arşivlenmiş takım veya yarışma değiştirilemez."); }
        return x;
    }
}