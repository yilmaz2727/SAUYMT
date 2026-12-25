using System.Net;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Competitions;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Infrastructure.Persistence;
namespace SAUYMT.IntegrationTests;
[Collection("postgres")]
public sealed class CompetitionTests(ClubFixture fixture)
{
    private IClubAccess Access(ClubDbContext db,Guid user)=>fixture.Access(db,user,user==fixture.Admin?ClubRoles.SuperAdmin:ClubRoles.Member);
    private CompetitionOperations Ops(ClubDbContext db,Guid? user=null){var access=Access(db,user??fixture.Leader);return new(db,access,new(db,access),TimeProvider.System,new NoPush());}
    private async Task<Guid> Competition(ClubDbContext db,bool approved=true,int min=1,int max=4)
    {
        (await db.Committees.SingleAsync(x=>x.Id==fixture.CommitteeA)).IsCompetition=true;await db.SaveChangesAsync();
        var category=await Ops(db,fixture.Admin).SaveCategoryAsync(null,Guid.Empty,"Test category "+Guid.NewGuid(),true);
        var id=await Ops(db,fixture.Member).SaveCompetitionAsync(new(){Title="Fictional AI Hackathon "+Guid.NewGuid(),Organizer="Fictional organizer",CommitteeId=fixture.CommitteeA,TermId=fixture.Term,CategoryId=category,ResearchOwnerId=fixture.Member,MinimumTeamSize=min,MaximumTeamSize=max});
        if(approved){var x=await db.Competitions.SingleAsync(x=>x.Id==id);await Ops(db).EvaluateAsync(new(){CompetitionId=id,Version=x.Version,Decision=CompetitionStatus.Recommended});await Ops(db,fixture.Admin).EvaluateAsync(new(){CompetitionId=id,Version=x.Version,Decision=CompetitionStatus.Approved});}return id;
    }
    private async Task<Guid> Team(ClubDbContext db,Guid? competitionId=null,Guid? captain=null)=>await Ops(db).SaveTeamAsync(new(){CompetitionId=competitionId??await Competition(db),Name="Fictional test team "+Guid.NewGuid(),CaptainId=captain??fixture.Leader});
    private async Task<Guid> Opening(ClubDbContext db,Guid teamId,int seats=1){var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==teamId);return await Ops(db,t.CaptainId).SaveOpeningAsync(new(){TeamId=teamId,TeamVersion=t.Version,Role="Backend Developer",Seats=seats});}
    [Fact]public async Task Research_member_creates_competition_with_unannounced_dates_and_board_approves_separately(){await using var db=fixture.OpenDb();var id=await Competition(db);var x=await db.Competitions.SingleAsync(x=>x.Id==id);Assert.Null(x.ApplicationDeadline);Assert.Equal(CompetitionStatus.Approved,x.Status);Assert.Equal(2,await db.CompetitionEvaluations.CountAsync(e=>e.CompetitionId==id));}
    [Fact]public async Task Committee_leader_cannot_approve_own_participation(){await using var db=fixture.OpenDb();var id=await Competition(db,false);var x=await db.Competitions.SingleAsync(x=>x.Id==id);await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db).EvaluateAsync(new(){CompetitionId=id,Version=x.Version,Decision=CompetitionStatus.Approved}));}
    [Fact]public async Task Accepted_application_creates_one_membership_without_committee_membership_and_replays_safely()
    {
        await using var db=fixture.OpenDb();var team=await Team(db,captain:fixture.Member);var opening=await Opening(db,team);var application=await Ops(db,fixture.Outsider).ApplyAsync(new(){OpeningId=opening,Motivation="Build a backend",Experience="C#"});var a=await db.CompetitionTeamApplications.SingleAsync(x=>x.Id==application);var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==team);var oldTeamVersion=t.Version;var oldApplicationVersion=a.Version;
        await Ops(db,fixture.Member).ReviewApplicationAsync(a.Id,a.Version,t.Version,true,"Accepted");await Ops(db,fixture.Member).ReviewApplicationAsync(a.Id,oldApplicationVersion,oldTeamVersion,true,"Replay");Assert.Equal(1,await db.CompetitionTeamMembers.CountAsync(x=>x.TeamId==team&&x.UserId==fixture.Outsider&&x.IsActive));Assert.False(await db.Memberships.AnyAsync(x=>x.CommitteeId==fixture.CommitteeA&&x.UserId==fixture.Outsider));
        var permissions=new CompetitionAccess(db,Access(db,fixture.Outsider));Assert.Equal(team,(await permissions.RequireTeamAsync(team,false)).Id);await Assert.ThrowsAsync<AccessDeniedException>(()=>permissions.RequireTeamAsync(team,true));
    }
    [Fact]public async Task Repeated_application_returns_existing_record(){await using var db=fixture.OpenDb();var team=await Team(db);var opening=await Opening(db,team);var input=new CompetitionApplicationInput{OpeningId=opening,Motivation="Interested"};var first=await Ops(db,fixture.Outsider).ApplyAsync(input);Assert.Equal(first,await Ops(db,fixture.Outsider).ApplyAsync(input));Assert.Equal(1,await db.CompetitionTeamApplications.CountAsync(x=>x.OpeningId==opening&&x.UserId==fixture.Outsider));}
    [Fact]public async Task Team_size_cap_and_single_team_rule_are_enforced(){await using var db=fixture.OpenDb();var competition=await Competition(db,max:1);var team=await Team(db,competition);var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==team);await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).SaveMemberAsync(team,t.Version,fixture.Outsider,"Developer",true));db.ClearTracking();await Assert.ThrowsAsync<BusinessRuleException>(()=>Team(db,competition));}
    [Fact]public async Task Opening_and_checklist_ids_cannot_be_moved_between_teams(){await using var db=fixture.OpenDb();var competition=await Competition(db);var first=await Team(db,competition);var second=await Team(db,competition,fixture.Member);var o=await Opening(db,first);var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==second);await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db).SaveOpeningAsync(new(){Id=o,Version=Guid.NewGuid(),TeamId=second,TeamVersion=t.Version,Role="Hijack"}));}
    [Fact]public async Task Unrelated_member_cannot_read_team_by_id(){await using var db=fixture.OpenDb();var team=await Team(db);var access=Access(db,fixture.Outsider);await Assert.ThrowsAsync<AccessDeniedException>(()=>new CompetitionAccess(db,access).RequireTeamAsync(team,false));}
    [Fact]public async Task Checklist_tracks_completion_and_not_applicable(){await using var db=fixture.OpenDb();var team=await Team(db);var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==team);var c=await db.CompetitionChecklistItems.FirstAsync(x=>x.TeamId==team);await Ops(db).SaveChecklistAsync(new(){Id=c.Id,Version=c.Version,TeamId=team,TeamVersion=t.Version,Title=c.Title,Status=ChecklistStatus.Completed});Assert.NotNull(c.CompletedAt);Assert.Equal(13,await db.CompetitionChecklistItems.CountAsync(x=>x.TeamId==team));}
    [Fact]public async Task Registration_does_not_allow_skipping_submission_workflow(){await using var db=fixture.OpenDb();var team=await Team(db);var t=await db.CompetitionTeams.SingleAsync(x=>x.Id==team);var r=await db.CompetitionTeamRegistrations.SingleAsync(x=>x.TeamId==team);await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db).SaveRegistrationAsync(new(){TeamId=team,TeamVersion=t.Version,Version=r.Version,Status=TeamRegistrationStatus.Finalist}));}
    [Fact]public async Task Recruitment_projection_excludes_private_research_notes(){await using var db=fixture.OpenDb();var team=await Team(db);await Opening(db,team);var access=Access(db,fixture.Outsider);var cards=await new CompetitionQueries(db,new(db,access),access,TimeProvider.System).OpeningsAsync(null,fixture.Term,1);Assert.Contains(cards,x=>x.TeamId==team);Assert.DoesNotContain(typeof(CompetitionOpeningCard).GetProperties(),p=>p.Name.Contains("Notes")||p.Name.Contains("Email"));}
    [Fact]public async Task Direct_HTTP_team_access_is_denied_to_unrelated_member(){await using var db=fixture.OpenDb();var team=await Team(db);using var client=await fixture.LoginAsync("outsider");var response=await client.GetAsync("/Competition/Team/"+team);Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);Assert.Contains("/Account/Denied",response.Headers.Location!.ToString());}
    [Fact]public async Task Leader_can_render_dashboard_team_documents_and_edit_forms()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var competition=await db.CompetitionTeams.Where(x=>x.Id==team).Select(x=>x.CompetitionId).SingleAsync();using var client=await fixture.LoginAsync("leader");
        foreach(var path in new[]{"/Competition","/Competition/Details/"+competition,"/Competition/Team/"+team,"/Competition/Opening?teamId="+team,"/Competition/Checklist?teamId="+team,"/Competition/Registration?teamId="+team})Assert.Equal(HttpStatusCode.OK,(await client.GetAsync(path)).StatusCode);
    }
    private sealed class NoPush:INotificationPush{public Task SendAsync(Guid userId,CancellationToken ct=default)=>Task.CompletedTask;}
}