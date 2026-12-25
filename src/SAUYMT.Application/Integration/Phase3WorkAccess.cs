using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Application.Integration;

public sealed class Phase3WorkAccess(IClubDbContext db,ICompetitionDbContext competitions,IClubAccess access,CompetitionAccess competition,MediaAccess media)
{
    public async Task RequireReadAsync(WorkItem item,CancellationToken ct=default)
    {
        if(!await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct)||!await access.VisibleWork().AnyAsync(x=>x.Id==item.Id,ct))throw new AccessDeniedException();
        await WorkReadGuard.RequireAsync(item,access,ct);
    }
    public async Task<bool> CanManageAsync(WorkItem item,CancellationToken ct=default)
    {
        if(!await db.Members.AnyAsync(x=>x.Id==access.UserId&&x.IsActive,ct))return false;
        if(item.CompetitionTeamId is {} team){var t=await competition.RequireTeamAsync(team,false,ct);return await competition.CanManageTeamAsync(t,ct);}
        if(item.MediaRequestId is {} request){var r=await media.RequireRequestAsync(request,false,ct);return await media.CanManageAsync(r,ct);}
        return await access.CanAccessAsync(item.CommitteeId,item.TermId,true,ct);
    }
    public async Task RequireManageAsync(WorkItem item,CancellationToken ct=default)
    {
        if(!await CanManageAsync(item,ct))throw new AccessDeniedException();
        if(item.CompetitionTeamId is {} t)await competition.RequireTeamAsync(t,true,ct);
        if(item.CompetitionId is {} c)await competition.RequireCompetitionAsync(c,true,ct);
        if(item.MediaRequestId is {} r)await media.RequireRequestAsync(r,true,ct);
    }
    public async Task RequireOpenSourceAsync(WorkItem item,CancellationToken ct=default)
    {
        if(!await db.Committees.AnyAsync(x=>x.Id==item.CommitteeId&&x.IsActive,ct))throw new BusinessRuleException("Kaynak komitesi aktif olmalıdır.");
        if(item.CompetitionTeamId is {} t)
        {
            var team=await competition.RequireTeamAsync(t,false,ct);
            if(team.IsArchived||team.Competition.IsArchived)throw new BusinessRuleException("Arşivlenmiş takımın görevleri değiştirilemez.");
        }
        if(item.CompetitionId is {} c)
        {
            var contest=await competition.RequireCompetitionAsync(c,false,ct);
            if(contest.IsArchived)throw new BusinessRuleException("Arşivlenmiş yarışmanın görevleri değiştirilemez.");
        }
        if(item.MediaRequestId is {} r){var request=await media.RequireRequestAsync(r,false,ct);await media.OpenAsync(request,ct);}
    }
    public async Task ValidateSourceAsync(WorkItem item,Guid? competitionId,Guid? teamId,Guid? mediaId,Guid? eventId,CancellationToken ct)
    {
        if(new[]{competitionId,teamId,mediaId,eventId,item.SponsorshipRequestId,item.SponsorshipOpportunityId}.Count(x=>x.HasValue)>1)throw new BusinessRuleException("Görev için tek bir kaynak seçin.");
        Guid committee=item.CommitteeId,term=item.TermId;
        if(teamId is {} t){var source=await competition.RequireTeamAsync(t,true,ct);committee=source.CommitteeId;term=source.TermId;}
        if(competitionId is {} c){var source=await competition.RequireCompetitionAsync(c,true,ct);committee=source.CommitteeId;term=source.TermId;}
        if(mediaId is {} m){var source=await media.RequireRequestAsync(m,true,ct);committee=source.CommitteeId;term=source.TermId;}
        if(committee!=item.CommitteeId||term!=item.TermId)throw new BusinessRuleException("Görev kaynağı aynı komite ve döneme ait olmalıdır.");
    }
    public async Task RequireAssigneeAsync(WorkItem item,Guid user,CancellationToken ct)
    {
        if(item.CompetitionTeamId is {} t)
        {
            if(!await competitions.CompetitionTeams.AnyAsync(x=>x.Id==t&&(x.CaptainId==user||x.Members.Any(m=>m.UserId==user&&m.IsActive))&&db.Members.Any(u=>u.Id==user&&u.IsActive),ct))throw new BusinessRuleException("Sorumlu takımın aktif üyesi olmalıdır.");
        }
        else if(!await db.Memberships.AnyAsync(m=>m.UserId==user&&m.User.IsActive&&m.CommitteeId==item.CommitteeId&&m.TermId==item.TermId,ct))throw new BusinessRuleException("Sorumlu komitenin bu dönemdeki aktif üyesi olmalıdır.");
    }
}
