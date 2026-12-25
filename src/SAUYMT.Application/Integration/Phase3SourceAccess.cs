using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;

namespace SAUYMT.Application.Integration;

public sealed class Phase3SourceAccess(IClubDbContext db,IClubAccess access,CompetitionAccess competition,SponsorshipAccess sponsor) : IPhase3SourceAccess
{
    public async Task<Phase3SourceScope> RequireAsync(Phase3Source s,bool manage,CancellationToken ct=default)
    {
        if(!await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct))throw new AccessDeniedException();
        if(new[]{s.EventId,s.CompetitionId,s.CompetitionTeamId,s.SponsorshipAgreementId,s.SponsorObligationId,s.AnnouncementId,s.GeneralCommitteeId}.Count(x=>x.HasValue)!=1||s.GeneralCommitteeId.HasValue!=s.GeneralTermId.HasValue)throw new BusinessRuleException("Tek bir geçerli kaynak seçin.");
        Phase3SourceScope result;
        if(s.EventId is {} e)
        {
            var x=await db.Events.SingleOrDefaultAsync(x=>x.Id==e,ct)??throw new AccessDeniedException();
            await access.RequireAsync(x.CommitteeId,x.TermId,manage,ct);
            if(manage&&x.IsArchived)throw new BusinessRuleException("Arşivlenmiş etkinlik değiştirilemez.");
            result=new(x.CommitteeId,x.TermId,x.Title);
        }
        else if(s.CompetitionTeamId is {} t){var x=await competition.RequireTeamAsync(t,manage,ct);result=new(x.CommitteeId,x.TermId,x.Name);}
        else if(s.CompetitionId is {} c){var x=await competition.RequireCompetitionAsync(c,manage,ct);result=new(x.CommitteeId,x.TermId,x.Title);}
        else if(s.SponsorObligationId is {} o)
        {
            var x=await db.SponsorObligations.Include(x=>x.WorkItem).ThenInclude(x=>x.Assignments).Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).SingleOrDefaultAsync(x=>x.Id==o,ct)??throw new AccessDeniedException();
            var destination=await access.CanAccessAsync(x.WorkItem.CommitteeId,x.WorkItem.TermId,true,ct)||(!manage&&x.WorkItem.Assignments.Any(a=>a.UserId==access.UserId)&&await access.CanAccessAsync(x.WorkItem.CommitteeId,x.WorkItem.TermId,false,ct));
            if(!access.IsBoard&&!destination)await sponsor.OpportunityAsync(x.Agreement.OpportunityId,manage,ct);
            if(manage&&x.WorkItem.IsArchived)throw new BusinessRuleException("Arşivlenmiş yükümlülük değiştirilemez.");
            result=new(x.Agreement.Opportunity.CommitteeId,x.WorkItem.TermId,x.WorkItem.Title);
        }
        else if(s.SponsorshipAgreementId is {} a)
        {
            var x=await db.SponsorshipAgreements.Include(x=>x.Opportunity).SingleOrDefaultAsync(x=>x.Id==a,ct)??throw new AccessDeniedException();
            await sponsor.OpportunityAsync(x.OpportunityId,manage,ct);result=new(x.Opportunity.CommitteeId,x.Opportunity.TermId,x.Opportunity.Title);
        }
        else if(s.AnnouncementId is {} n)
        {
            var x=await db.Announcements.SingleOrDefaultAsync(x=>x.Id==n,ct)??throw new AccessDeniedException();
            if(!access.IsBoard)throw new AccessDeniedException();
            var committee=await db.Committees.Where(x=>x.IsMedia&&x.IsActive).Select(x=>x.Id).SingleOrDefaultAsync(ct);
            if(committee==Guid.Empty)throw new BusinessRuleException("Medya yönlendirme komitesini seçin.");result=new(committee,x.TermId,x.Title);
        }
        else{await access.RequireAsync(s.GeneralCommitteeId!.Value,s.GeneralTermId!.Value,manage,ct);result=new(s.GeneralCommitteeId.Value,s.GeneralTermId.Value,"Genel içerik");}
        if(manage&&(!await db.Terms.AnyAsync(x=>x.Id==result.TermId&&!x.IsArchived,ct)||!await db.Committees.AnyAsync(x=>x.Id==result.CommitteeId&&x.IsActive,ct)))throw new BusinessRuleException("Kaynak komitesi ve dönem düzenlemeye açık olmalıdır.");
        if(manage)await RequireOpenAsync(s,ct);
        return result;
    }
    // State validation adds no permission: MediaAccess checks the actor before calling this guard.
    public async Task RequireOpenAsync(Phase3Source s,CancellationToken ct=default)
    {
        Guid committee,term;bool closed=false;
        if(s.EventId is {} e){var x=await db.Events.SingleAsync(x=>x.Id==e,ct);committee=x.CommitteeId;term=x.TermId;closed=x.IsArchived;}
        else if(s.CompetitionTeamId is {} t)
        {
            var x=await ((ICompetitionDbContext)db).CompetitionTeams.Include(x=>x.Competition).SingleAsync(x=>x.Id==t,ct);
            committee=x.CommitteeId;term=x.TermId;closed=x.IsArchived||x.Competition.IsArchived;
        }
        else if(s.CompetitionId is {} c){var x=await ((ICompetitionDbContext)db).Competitions.SingleAsync(x=>x.Id==c,ct);committee=x.CommitteeId;term=x.TermId;closed=x.IsArchived;}
        else if(s.SponsorObligationId is {} o)
        {
            var x=await db.SponsorObligations.Include(x=>x.WorkItem).Include(x=>x.Agreement).ThenInclude(x=>x.Opportunity).SingleAsync(x=>x.Id==o,ct);
            committee=x.Agreement.Opportunity.CommitteeId;term=x.WorkItem.TermId;
            closed=x.WorkItem.IsArchived||x.Agreement.Status==Domain.Sponsorship.AgreementStatus.Cancelled||!await db.Committees.AnyAsync(c=>c.Id==x.WorkItem.CommitteeId&&c.IsActive,ct);
        }
        else if(s.SponsorshipAgreementId is {} a){var x=await db.SponsorshipAgreements.Include(x=>x.Opportunity).SingleAsync(x=>x.Id==a,ct);committee=x.Opportunity.CommitteeId;term=x.Opportunity.TermId;closed=x.Status==Domain.Sponsorship.AgreementStatus.Cancelled;}
        else if(s.AnnouncementId is {} n){term=await db.Announcements.Where(x=>x.Id==n).Select(x=>x.TermId).SingleAsync(ct);committee=await db.Committees.Where(x=>x.IsMedia&&x.IsActive).Select(x=>x.Id).SingleAsync(ct);}
        else {committee=s.GeneralCommitteeId??throw new AccessDeniedException();term=s.GeneralTermId??throw new AccessDeniedException();}
        if(closed||!await db.Committees.AnyAsync(x=>x.Id==committee&&x.IsActive,ct)||!await db.Terms.AnyAsync(x=>x.Id==term&&!x.IsArchived,ct))throw new BusinessRuleException("Kaynak kayıt, komite ve dönem düzenlemeye açık olmalıdır.");
    }
}
