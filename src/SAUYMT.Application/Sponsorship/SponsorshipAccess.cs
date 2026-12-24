using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.Application.Sponsorship;

public sealed class SponsorshipAccess(IClubDbContext db, IClubAccess access)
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
    public IQueryable<SponsorshipRequest> Requests() => db.SponsorshipRequests.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&(access.IsBoard || db.Memberships.Any(m=>m.UserId==access.UserId && m.TermId==x.TermId && (m.CommitteeId==x.CommitteeId || m.CommitteeId==x.SourceCommitteeId))));
    public async Task<SponsorshipOpportunity> OpportunityAsync(Guid id,bool write,CancellationToken ct=default)
    {
        var entity=await Opportunities().Include(x=>x.Company).Include(x=>x.Term).Include(x=>x.Assignments).ThenInclude(x=>x.User).Include(x=>x.Events).ThenInclude(x=>x.Event).Include(x=>x.Requests).SingleOrDefaultAsync(x=>x.Id==id,ct) ?? throw new AccessDeniedException();
        if(write) { await OpenAsync(entity.TermId,ct); if(!entity.Company.IsActive || !await db.Committees.AnyAsync(x=>x.Id==entity.CommitteeId && x.IsActive,ct)) throw new BusinessRuleException("Firma ve komite aktif olmalıdır."); }
        return entity;
    }
    public async Task<SponsorshipRequest> RequestAsync(Guid id,bool write,CancellationToken ct=default)
    {
        var entity=await Requests().Include(x=>x.Event).Include(x=>x.Items).Include(x=>x.Assignments).SingleOrDefaultAsync(x=>x.Id==id,ct) ?? throw new AccessDeniedException();
        if(write) await RequireScopeAsync(entity.CommitteeId,entity.TermId,true,ct);
        return entity;
    }
    public async Task MemberAsync(Guid id,Guid committee,Guid term,CancellationToken ct=default)
    { if(!await db.Memberships.AnyAsync(x=>x.UserId==id && x.CommitteeId==committee && x.TermId==term && x.User.IsActive,ct)) throw new BusinessRuleException("Sorumlu seçilen komitenin bu dönemdeki aktif üyesi olmalıdır."); }
}
