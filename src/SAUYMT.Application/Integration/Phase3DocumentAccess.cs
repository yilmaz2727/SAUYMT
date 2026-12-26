using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Operations;

namespace SAUYMT.Application.Integration;

public sealed class Phase3DocumentAccess(IClubDbContext db, CompetitionAccess competition, MediaAccess media, SponsorDocumentAccess sponsor,Phase3WorkAccess workAccess)
{
    public async Task<(string Controller,string Action,Guid Id)> RequireAsync(Document d,bool write,CancellationToken ct=default)
    {
        var count = new[] {d.WorkItemId,d.CompanyId,d.SponsorshipRequestId,d.SponsorshipOpportunityId,d.SponsorshipAgreementId,d.SponsorshipInteractionId,d.SponsorshipDeliveryId,d.SponsorObligationId,d.CompetitionId,d.CompetitionTeamId,d.MediaRequestId,d.MediaContentVersionId,d.MediaAlbumItemId}.Count(x=>x.HasValue);
        if(count!=1)throw new BusinessRuleException("Tek bir belge kaynağı seçin.");
        if(d.WorkItemId is {} w)
        {
            var work=await db.WorkItems.Include(x=>x.Assignments).Include(x=>x.Term).SingleAsync(x=>x.Id==w,ct);
            if(write){await workAccess.RequireManageAsync(work,ct);if(work.IsArchived||work.Term.IsArchived)throw new BusinessRuleException("Arşivlenmiş göreve belge eklenemez.");}
            else await workAccess.RequireReadAsync(work,ct);
            return("Work","Details",w);
        }
        if(d.CompetitionId is {} c){await competition.RequireCompetitionAsync(c,write,ct);return("Competition","Details",c);}
        if(d.CompetitionTeamId is {} t){await competition.RequireTeamAsync(t,write,ct);return("Competition","Team",t);}
        if(d.MediaRequestId is {} r)
        {
            if(write){try{await media.RequireReviewerAsync(r,ct);}catch(AccessDeniedException){await media.RequireRequestAsync(r,true,ct);}}
            else await media.RequireRequestAsync(r,false,ct);
            return("Media","Details",r);
        }
        if(d.MediaContentVersionId is {} v)
        {
            var version=write?await media.RequireVersionUploadAsync(v,ct):await media.RequireVersionAsync(v,false,ct);
            if(write){version.UpdatedAt=DateTimeOffset.UtcNow;var parent=await media.RequireRequestAsync(version.MediaRequestId,true,ct);parent.UpdatedAt=DateTimeOffset.UtcNow;}
            return("Media","Details",version.MediaRequestId);
        }
        if(d.MediaAlbumItemId is {} a){var item=await media.RequireAlbumItemAsync(a,write,ct);return("Media","Album",item.AlbumId);}
        var target=await sponsor.RequireAsync(d,write,ct);return(target.Action=="Work"?"Work":"Sponsorship",target.Action=="Work"?"Details":target.Action,target.Id);
    }
}
