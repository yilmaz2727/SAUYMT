using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Media;
using SAUYMT.Domain.Media;

namespace SAUYMT.Application.Integration;

public sealed class Phase3CalendarFeed(ICompetitionDbContext competitions,IMediaDbContext media,CompetitionAccess competitionAccess,MediaAccess mediaAccess,IClubAccess access) : IPhase3CalendarFeed
{
    public async Task<List<Phase3CalendarEntry>> GetAsync(DateTimeOffset from,DateTimeOffset to,Guid? termId,CancellationToken ct=default)
    {
        var result=new List<Phase3CalendarEntry>();
        void Add(string title,DateTimeOffset? at,string url,string color)
        {if(at.HasValue&&at>=from&&at<to)result.Add(new(title,at.Value,at.Value,url,color));}
        var teamCompetitionIds=competitionAccess.Teams().Where(x=>!x.IsArchived).Select(x=>x.CompetitionId);
        var ids=competitionAccess.Competitions().Select(x=>x.Id);
        var rows=await competitions.Competitions.Where(x=>!x.IsArchived&&(!termId.HasValue||x.TermId==termId)&&(ids.Contains(x.Id)||teamCompetitionIds.Contains(x.Id))).ToListAsync(ct);
        foreach(var row in rows)
        {
            var url="/Competition/Details/"+row.Id;
            // Recruited team members may see dates through their own team, even without research workspace access.
            if(!await competitionAccess.Competitions().AnyAsync(x=>x.Id==row.Id,ct))
            {var ownTeam=await competitionAccess.Teams().Where(x=>x.CompetitionId==row.Id&&!x.IsArchived).Select(x=>x.Id).FirstAsync(ct);url="/Competition/Team/"+ownTeam;}
            Add("Başvuru açılıyor · "+row.Title,row.ApplicationOpensAt,url,"#4867b5");
            Add("Son başvuru · "+row.Title,row.ApplicationDeadline,url,"#4867b5");
            Add("Yarışma · "+row.Title,row.StartsAt,url,"#4867b5");
            Add("Sonuç tarihi · "+row.Title,row.ResultAt,url,"#4867b5");
            foreach(var stage in await competitions.CompetitionStages.Where(x=>x.CompetitionId==row.Id&&!x.IsArchived).ToListAsync(ct))
            {Add("Aşama · "+stage.Title,stage.StartsAt,url,"#4867b5");Add("Aşama teslimi · "+stage.Title,stage.Deadline,url,"#4867b5");}
        }
        var requests=await mediaAccess.Requests().Where(x=>!x.IsArchived&&x.Stage!=MediaStage.Cancelled&&(!termId.HasValue||x.TermId==termId)).Include(x=>x.PublishingPlans).ToListAsync(ct);
        foreach(var request in requests)
        {
            try{await mediaAccess.RequireRequestAsync(request.Id,false,ct);}catch(AccessDeniedException){continue;}
            var url="/Media/Details/"+request.Id;
            var linkedTask=await access.VisibleWork().AnyAsync(x=>!x.IsArchived&&(x.MediaRequestId==request.Id||request.SponsorObligationId!=null&&media.SponsorObligations.Any(o=>o.Id==request.SponsorObligationId&&o.WorkItemId==x.Id)),ct);
            if(!linkedTask)Add("Medya teslimi · "+request.Title,request.DueAt,url,"#be6b29");
            Add("Tasarım incelemesi · "+request.Title,request.ReviewDueAt,url,"#be6b29");
            foreach(var plan in request.PublishingPlans.Where(x=>x.Status!=PublishingStatus.Cancelled))
                Add((plan.Status==PublishingStatus.Published?"Yayımlandı · ":"Paylaşım · ")+plan.Platform+" · "+request.Title,plan.Status==PublishingStatus.Published?plan.PublishedAt:plan.PlannedAt,url,"#be6b29");
        }
        return result;
    }
}
