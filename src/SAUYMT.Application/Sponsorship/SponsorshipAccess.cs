using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Application.Competitions;

namespace SAUYMT.Application.Sponsorship;

public sealed class SponsorshipAccess(IClubDbContext db, IClubAccess access,CompetitionAccess? teams=null)
{
    public async Task<bool> HasAreaAsync(CancellationToken ct=default) => await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct)&&(access.IsBoard || await db.Memberships.AnyAsync(x=>x.UserId==access.UserId && x.Committee.IsSponsorship,ct));
    public async Task RequireAreaAsync(bool manage=false,CancellationToken ct=default)
    {
        if(!await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct))throw new AccessDeniedException();
        if(access.IsBoard) return;
        if(!await db.Memberships.AnyAsync(x=>x.UserId==access.UserId && x.User.IsActive && x.Committee.IsSponsorship && (!manage || x.IsLeader && !x.Term.IsArchived && x.Committee.IsActive),ct)) throw new AccessDeniedException();
    }
    public async Task RequireScopeAsync(Guid committeeId,Guid termId,bool manage,CancellationToken ct=default)
    {
        if(!await db.Committees.AnyAsync(x=>x.Id==committeeId && x.IsSponsorship,ct)) throw new AccessDeniedException();
        await access.RequireAsync(committeeId,termId,manage,ct);
        if(manage) await OpenAsync(termId,ct);
    }
    public async Task OpenAsync(Guid termId,CancellationToken ct=default)
    { if(!await db.Terms.AnyAsync(x=>x.Id==termId&&!x.IsArchived,ct)) throw new BusinessRuleException("Arşivlenmiş dönem değiştirilemez."); }
    public IQueryable<SponsorshipOpportunity> Opportunities() => db.SponsorshipOpportunities.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&(access.IsBoard || db.Memberships.Any(m=>m.UserId==access.UserId && m.CommitteeId==x.CommitteeId && m.TermId==x.TermId && (m.IsLeader || x.Assignments.Any(a=>a.UserId==access.UserId)))));
    public IQueryable<SponsorshipRequest> Requests() => db.SponsorshipRequests.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&(access.IsBoard || db.Memberships.Any(m=>m.UserId==access.UserId && m.TermId==x.TermId && (m.CommitteeId==x.CommitteeId || m.CommitteeId==x.SourceCommitteeId)) || (x.CompetitionTeamId!=null&&(x.CompetitionTeam!.CaptainId==access.UserId||x.CompetitionTeam.Members.Any(m=>m.UserId==access.UserId&&m.IsActive)))));
    public async Task<SponsorshipOpportunity> OpportunityAsync(Guid id,bool write,CancellationToken ct=default)
    {
        var entity=await Opportunities().Include(x=>x.Company).Include(x=>x.Term).Include(x=>x.Assignments).ThenInclude(x=>x.User).Include(x=>x.Events).ThenInclude(x=>x.Event).Include(x=>x.Requests).SingleOrDefaultAsync(x=>x.Id==id,ct) ?? throw new AccessDeniedException();
        if(write) { await OpenAsync(entity.TermId,ct); if(!entity.Company.IsActive || !await db.Committees.AnyAsync(x=>x.Id==entity.CommitteeId && x.IsActive,ct)) throw new BusinessRuleException("Firma ve komite aktif olmalıdır."); }
        return entity;
    }
    public async Task<SponsorshipRequest> RequestAsync(Guid id,bool write,CancellationToken ct=default)
    {
        var entity=await Requests().Include(x=>x.Event).Include(x=>x.CompetitionTeam).Include(x=>x.Items).Include(x=>x.Assignments).SingleOrDefaultAsync(x=>x.Id==id,ct) ?? throw new AccessDeniedException();
        if(write) await RequireScopeAsync(entity.CommitteeId,entity.TermId,true,ct);
        return entity;
    }
    public async Task RequireSourceAsync(SponsorshipRequest request,bool manage,CancellationToken ct=default)
    {
        if(request.EventId is {} eventId)
        {
            var parent=await db.Events.SingleAsync(x=>x.Id==eventId,ct);
            await access.RequireAsync(parent.CommitteeId,parent.TermId,manage,ct);
            if(manage&&(parent.IsArchived||parent.Status is Domain.Events.EventStatus.Cancelled or Domain.Events.EventStatus.Completed))throw new BusinessRuleException("Kapalı etkinlik değiştirilemez.");
        }
        else if(request.CompetitionTeamId is {} teamId&&teams!=null)await teams.RequireTeamAsync(teamId,manage,ct);
        else throw new AccessDeniedException();
        if(manage)await OpenAsync(request.TermId,ct);
    }
    public async Task<bool> CanManageSourceAsync(SponsorshipRequest request,CancellationToken ct=default)
    {
        try {await RequireSourceAsync(request,true,ct);return true;}
        catch(AccessDeniedException){return false;}
        catch(BusinessRuleException){return false;}
    }
    public async Task MemberAsync(Guid id,Guid committee,Guid term,CancellationToken ct=default)
    { if(!await db.Memberships.AnyAsync(x=>x.UserId==id && x.CommitteeId==committee && x.TermId==term && x.User.IsActive,ct)) throw new BusinessRuleException("Sorumlu seçilen komitenin bu dönemdeki aktif üyesi olmalıdır."); }
}
