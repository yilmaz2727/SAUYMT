using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Integration;
using SAUYMT.Application.Media;
using SAUYMT.Application.Operations;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.IntegrationTests;

[Collection("postgres")]
public sealed class Phase3CrossModuleTests(ClubFixture fixture)
{
    private IClubAccess Access(ClubDbContext db,Guid user)=>fixture.Access(db,user,user==fixture.Admin?ClubRoles.SuperAdmin:ClubRoles.Member);
    private CompetitionAccess Competitions(ClubDbContext db,Guid user)=>new(db,Access(db,user));
    private SponsorshipAccess Sponsors(ClubDbContext db,Guid user)=>new(db,Access(db,user),Competitions(db,user));
    private Phase3SourceAccess Sources(ClubDbContext db,Guid user)=>new(db,Access(db,user),Competitions(db,user),Sponsors(db,user));
    private MediaAccess MediaAccess(ClubDbContext db,Guid user)=>new(db,Access(db,user),Sources(db,user));
    private Phase3WorkflowHooks Hooks(ClubDbContext db)=>new(db,db,TimeProvider.System);
    private MediaOperations Media(ClubDbContext db,Guid user)=>new(db,Access(db,user),MediaAccess(db,user),Sources(db,user),Hooks(db),TimeProvider.System,new NoPush());
    private SponsorshipOperations Sponsor(ClubDbContext db,Guid user)=>new(db,Access(db,user),Sponsors(db,user),TimeProvider.System,new NoPush(),Sources(db,user));
    private Phase3WorkAccess WorkAccess(ClubDbContext db,Guid user)=>new(db,db,Access(db,user),Competitions(db,user),MediaAccess(db,user));
    private ClubOperations Work(ClubDbContext db,Guid user)=>new(db,Access(db,user),TimeProvider.System,new NoPush(),null,WorkAccess(db,user),Hooks(db));
    private async Task Routing(ClubDbContext db)
    {
        (await db.Committees.SingleAsync(x=>x.Id==fixture.CommitteeA)).IsCompetition=true;
        (await db.Committees.SingleAsync(x=>x.Id==fixture.MediaCommittee)).IsMedia=true;
        await db.SaveChangesAsync();
    }
    private async Task<CompetitionTeam> Team(ClubDbContext db,Guid? captain=null)
    {
        await Routing(db);
        var category=new CompetitionCategory{Name="QA "+Guid.NewGuid(),NormalizedName=Guid.NewGuid().ToString()};
        var competition=new Competition{CommitteeId=fixture.CommitteeA,TermId=fixture.Term,Category=category,Title="QA contest "+Guid.NewGuid(),Organizer="Fictional organizer",ResearchOwnerId=fixture.Leader,MaximumTeamSize=5,AllowMultipleTeamsPerMember=true,ApplicationDeadline=DateTimeOffset.UtcNow.AddHours(3)};
        var team=new CompetitionTeam{Competition=competition,CommitteeId=fixture.CommitteeA,TermId=fixture.Term,Name="QA team "+Guid.NewGuid(),CaptainId=captain??fixture.Outsider};
        team.Members.Add(new(){UserId=team.CaptainId});
        team.Members.Add(new(){UserId=fixture.MediaOther});
        team.Registration=new CompetitionTeamRegistration();
        db.CompetitionTeams.Add(team);await db.SaveChangesAsync();return team;
    }
    private async Task<MediaRequest> Request(ClubDbContext db,Guid eventId,MediaContentType content=MediaContentType.Poster,bool required=true)
    {
        await Routing(db);
        var id=await Media(db,fixture.Leader).SaveRequestAsync(new(){EventId=eventId,Title="QA media "+Guid.NewGuid(),ContentType=content,DueAt=ClubTime.Local(DateTimeOffset.UtcNow.AddHours(2)),IsRequired=required});
        return await db.MediaRequests.SingleAsync(x=>x.Id==id);
    }
    private async Task<MediaContentVersion> Draft(ClubDbContext db,MediaRequest request)
    {
        await Media(db,fixture.Admin).AssignAsync(request.Id,request.Version,[fixture.MediaMember]);
        var id=await Media(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=request.Id,Version=request.Version,Description="QA design"});
        return await db.MediaContentVersions.SingleAsync(x=>x.Id==id);
    }
    private async Task<MediaContentVersion> Approve(ClubDbContext db,MediaRequest request)
    {
        var v=await Draft(db,request);
        db.Documents.Add(new(){MediaContentVersionId=v.Id,OriginalName="qa.png",StorageKey=Guid.NewGuid().ToString("N")+".png",ContentType="image/png",Size=8});await db.SaveChangesAsync();
        await Media(db,fixture.MediaMember).SubmitVersionAsync(v.Id,request.Version);
        await Media(db,fixture.Admin).ReviewAsync(v.Id,request.Version,MediaReviewDecision.Approve,"QA approved");return v;
    }
    private async Task<(Guid Agreement,Guid Item)> Agreement(ClubDbContext db,Guid[] requestIds,decimal committed=1000)
    {
        var company=await Sponsor(db,fixture.SponsorLeader).SaveCompanyAsync(new(){Name="QA fictional sponsor "+Guid.NewGuid(),Notes="PRIVATE_NEGOTIATION",Email="private@example.test"});
        var opId=await Sponsor(db,fixture.SponsorLeader).SaveOpportunityAsync(new(){CompanyId=company,TermId=fixture.Term,Title="QA conversation",RequestIds=requestIds.ToList(),UserIds=[fixture.SponsorMember],Notes="PRIVATE_NEGOTIATION"});
        var op=await db.SponsorshipOpportunities.SingleAsync(x=>x.Id==opId);
        foreach(var state in new[]{OpportunityStatus.ToContact,OpportunityStatus.Contacted,OpportunityStatus.Negotiating})await Sponsor(db,fixture.SponsorMember).ChangeOpportunityStatusAsync(op.Id,op.Version,state,"QA contact");
        var agreement=await Sponsor(db,fixture.SponsorLeader).CreateAgreementAsync(op.Id,op.Version,"QA terms");
        var a=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==agreement);
        var item=await Sponsor(db,fixture.SponsorLeader).AddAgreementItemAsync(new(){AgreementId=agreement,Version=a.Version,Description="Cash promise",Kind=SupportKind.Cash,Committed=committed,Currency="TRY",Unit="TRY"});return(agreement,item);
    }
    [Fact]public async Task Team_task_uses_actual_team_members_without_creating_committee_memberships()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);
        Assert.False(await db.Memberships.AnyAsync(x=>x.UserId==fixture.Outsider&&x.CommitteeId==fixture.CommitteeA));
        var id=await Work(db,fixture.Outsider).SaveWorkAsync(new(){CompetitionTeamId=team.Id,CommitteeId=team.CommitteeId,TermId=team.TermId,Title="QA team task",AssigneeIds=[fixture.MediaOther],DueAt=DateTime.Today.AddDays(1)});
        var task=await db.WorkItems.Include(x=>x.Assignments).SingleAsync(x=>x.Id==id);
        await WorkAccess(db,fixture.MediaOther).RequireReadAsync(task);
        await Assert.ThrowsAsync<AccessDeniedException>(()=>WorkAccess(db,fixture.SponsorMember).RequireReadAsync(task));
        await Work(db,fixture.MediaOther).ChangeWorkStatusAsync(id,task.Version,WorkStatus.InProgress);
        Assert.Equal(WorkStatus.InProgress,task.Status);
        Assert.False(await db.Memberships.AnyAsync(x=>(x.UserId==fixture.Outsider||x.UserId==fixture.MediaOther)&&x.CommitteeId==fixture.CommitteeA));
    }
    [Fact]public async Task Team_sponsor_replay_is_scoped_to_the_actual_team_and_does_not_create_events()
    {
        await using var db=fixture.OpenDb();var a=await Team(db);var b=await Team(db);var eventCount=await db.Events.CountAsync();var key=Guid.NewGuid();
        var input=new RequestInput{CompetitionTeamId=a.Id,OperationKey=key,Title="QA team support",Target=400,Unit="TRY"};
        var first=await Sponsor(db,fixture.Outsider).SaveRequestAsync(input);Assert.Equal(first,await Sponsor(db,fixture.Outsider).SaveRequestAsync(input));
        input.CompetitionTeamId=b.Id;var second=await Sponsor(db,fixture.Outsider).SaveRequestAsync(input);Assert.NotEqual(first,second);
        Assert.Equal(eventCount,await db.Events.CountAsync());Assert.All(await db.SponsorshipRequests.Where(x=>x.Id==first||x.Id==second).ToListAsync(),x=>Assert.Null(x.EventId));
        await Assert.ThrowsAsync<AccessDeniedException>(()=>Sponsor(db,fixture.SponsorMember).SaveRequestAsync(new(){CompetitionTeamId=a.Id,Title="Wrong owner",Target=10}));
    }
    [Fact]public async Task Shared_team_sponsor_summary_counts_only_each_allocation_and_proportional_receipt()
    {
        await using var db=fixture.OpenDb();var a=await Team(db);var b=await Team(db);
        var ra=await Sponsor(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=a.Id,Title="QA 400",Target=400,Unit="TRY"});
        var rb=await Sponsor(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=b.Id,Title="QA 600",Target=600,Unit="TRY"});
        var (agreement,itemId)=await Agreement(db,[ra,rb]);var item=await db.SponsorshipAgreementItems.SingleAsync(x=>x.Id==itemId);
        await Sponsor(db,fixture.SponsorLeader).AllocateAsync(itemId,item.Version,await db.SponsorshipRequestItems.Where(x=>x.RequestId==ra).Select(x=>x.Id).SingleAsync(),400);
        await Sponsor(db,fixture.SponsorLeader).AllocateAsync(itemId,item.Version,await db.SponsorshipRequestItems.Where(x=>x.RequestId==rb).Select(x=>x.Id).SingleAsync(),600);
        var ag=await db.SponsorshipAgreements.SingleAsync(x=>x.Id==agreement);await Sponsor(db,fixture.Admin).DecideAgreementAsync(agreement,ag.Version,true);
        await Sponsor(db,fixture.SponsorLeader).DeliverAsync(new(){ItemId=itemId,Version=item.Version,Value=500});
        var query=new SponsorshipQueries(db,Access(db,fixture.Outsider),Sponsors(db,fixture.Outsider),TimeProvider.System,Sources(db,fixture.Outsider));
        var sa=Assert.Single(await query.TeamSummaryAsync(a.Id));var sb=Assert.Single(await query.TeamSummaryAsync(b.Id));
        Assert.Equal(400,Assert.Single(sa.Needs).Agreed);Assert.Equal(200,sa.Needs[0].Received);Assert.Equal(600,Assert.Single(sb.Needs).Agreed);Assert.Equal(300,sb.Needs[0].Received);
        var json=JsonSerializer.Serialize(new[]{sa,sb});Assert.DoesNotContain("PRIVATE_NEGOTIATION",json);Assert.DoesNotContain("private@example.test",json);
    }
    [Fact]public async Task Every_required_poster_must_be_approved_and_revision_reopens_ready_event()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var a=await Request(db,e);var b=await Request(db,e);
        await Approve(db,a);var checklist=await db.ChecklistItems.SingleAsync(x=>x.EventId==e&&x.MediaKind==MediaChecklistKind.PosterApproved);Assert.Equal(ChecklistStatus.Pending,checklist.Status);
        await Approve(db,b);Assert.Equal(ChecklistStatus.Completed,checklist.Status);
        var parent=await db.Events.SingleAsync(x=>x.Id==e);parent.Status=EventStatus.Ready;await db.SaveChangesAsync();
        await Media(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=a.Id,Version=a.Version,Description="QA new revision"});
        Assert.Null(a.ApprovedVersionId);Assert.Equal(ChecklistStatus.Pending,checklist.Status);Assert.Equal(EventStatus.Preparing,parent.Status);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Hooks(db).ValidateEventChecklistAsync(e,MediaChecklistKind.PosterApproved,ChecklistStatus.Completed));
    }
    [Fact]public async Task Publication_requires_current_approved_version_and_actual_post_proof()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var request=await Request(db,e,MediaContentType.Announcement);var v=await Approve(db,request);
        var plan=new MediaPlanInput{MediaRequestId=request.Id,MediaContentVersionId=v.Id,ParentVersion=request.Version,ResponsibleId=fixture.MediaMember,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddHours(2)),Platform=PublishingPlatform.Instagram};
        var id=await Media(db,fixture.Admin).SavePlanAsync(plan);var row=await db.MediaPublishingPlans.SingleAsync(x=>x.Id==id);
        var check=await db.ChecklistItems.SingleAsync(x=>x.EventId==e&&x.MediaKind==MediaChecklistKind.AnnouncementPublished);Assert.Equal(ChecklistStatus.Pending,check.Status);
        plan.Id=id;plan.Version=row.Version;plan.ParentVersion=request.Version;plan.Status=PublishingStatus.Published;
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.Admin).SavePlanAsync(plan));
        plan.PublishedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddMinutes(-1));plan.PublishedUrl="https://example.test/qa-post";
        await Media(db,fixture.Admin).SavePlanAsync(plan);Assert.Equal(ChecklistStatus.Completed,check.Status);Assert.Equal(MediaStage.Published,request.Stage);
    }
    [Fact]public async Task New_revision_preserves_old_files_and_blocks_old_version_publication()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var r=await Request(db,e);var v=await Approve(db,r);
        var id=await Media(db,fixture.Admin).SavePlanAsync(new(){MediaRequestId=r.Id,MediaContentVersionId=v.Id,ParentVersion=r.Version,ResponsibleId=fixture.MediaMember,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddHours(2))});
        var newest=await Media(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=r.Id,Version=r.Version,Description="QA v2"});
        Assert.NotEqual(v.Id,newest);Assert.True(await db.Documents.AnyAsync(d=>d.MediaContentVersionId==v.Id));Assert.Null(r.ApprovedVersionId);
        var plan=await db.MediaPublishingPlans.SingleAsync(x=>x.Id==id);Assert.Equal(PublishingStatus.Postponed,plan.Status);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.Admin).SavePlanAsync(new(){Id=id,Version=plan.Version,MediaRequestId=r.Id,MediaContentVersionId=v.Id,ParentVersion=r.Version,ResponsibleId=fixture.MediaMember,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow)}));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>MediaAccess(db,fixture.MediaMember).RequireVersionUploadAsync(v.Id));
    }
    [Fact]public async Task Private_media_documents_reject_unassigned_users_and_multiple_parents()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var r=await Request(db,e);var v=await Draft(db,r);
        var doc=new Document{MediaContentVersionId=v.Id,OriginalName="private.png",StorageKey=Guid.NewGuid().ToString("N")+".png",ContentType="image/png",Size=8};db.Documents.Add(doc);await db.SaveChangesAsync();
        using var outsider=await fixture.LoginAsync("mediaother");var denied=await outsider.GetAsync("/Documents/Download/"+doc.Id);Assert.Equal(HttpStatusCode.Redirect,denied.StatusCode);Assert.Contains("/Account/Denied",denied.Headers.Location?.OriginalString);
        using var admin=await fixture.LoginAsync("admin");var token=await ClubFixture.TokenAsync(admin,"/Media/Details/"+r.Id);
        using var content=new MultipartFormDataContent();content.Add(new StringContent(token),"__RequestVerificationToken");content.Add(new StringContent(r.Id.ToString()),"mediaRequestId");content.Add(new StringContent(v.Id.ToString()),"mediaContentVersionId");
        var image=new ByteArrayContent([137,80,78,71,13,10,26,10]);image.Headers.ContentType=new MediaTypeHeaderValue("image/png");content.Add(image,"file","qa.png");
        var response=await admin.PostAsync("/Documents/Upload",content);Assert.Equal(HttpStatusCode.Conflict,response.StatusCode);Assert.Equal(1,await db.Documents.CountAsync(d=>d.MediaContentVersionId==v.Id));
    }
    [Fact]public async Task Direct_database_constraints_reject_cross_request_approved_version_and_mixed_document_sources()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var a=await Request(db,e);var b=await Request(db,e);var version=await Draft(db,a);
        b.ApprovedVersionId=version.Id;await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());db.ChangeTracker.Clear();
        db.Documents.Add(new(){MediaRequestId=a.Id,MediaContentVersionId=version.Id,OriginalName="bad.png",StorageKey=Guid.NewGuid().ToString("N")+".png",ContentType="image/png",Size=8});
        await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
    }
    [Fact]public async Task Calendar_is_scope_filtered_and_recruited_members_link_to_their_team()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var request=await Request(db,e);
        var a=Access(db,fixture.Outsider);var feed=new Phase3CalendarFeed(db,db,Competitions(db,fixture.Outsider),MediaAccess(db,fixture.Outsider),a);
        var entries=await feed.GetAsync(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(2),fixture.Term);
        Assert.Contains(entries,x=>x.Url=="/Competition/Team/"+team.Id);Assert.DoesNotContain(entries,x=>x.Url=="/Media/Details/"+request.Id);
        Assert.Empty(await feed.GetAsync(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(2),Guid.NewGuid()));
    }
    [Fact]public async Task Reminder_replay_deduplicates_competition_and_media_deadlines()
    {
        await using var db=fixture.OpenDb();await Team(db);var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var request=await Request(db,e);await Draft(db,request);
        var processor=new Phase3ReminderProcessor(db,db,TimeProvider.System,new NoPush(),new());
        Assert.True(await processor.RunAsync()>0);Assert.Equal(0,await processor.RunAsync());
        var keys=await db.Notifications.Where(x=>x.DeduplicationKey.StartsWith("phase3-reminder:")).Select(x=>new{x.UserId,x.DeduplicationKey}).ToListAsync();Assert.Equal(keys.Count,keys.Distinct().Count());
    }
    [Fact]public async Task Media_obligation_requires_approval_and_evidence_and_new_revision_reopens_task()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var need=await Sponsor(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=team.Id,Title="QA obligation support",Target=1000,Unit="TRY"});var(agreement,_)=await Agreement(db,[need]);
        var taskId=await Sponsor(db,fixture.SponsorLeader).CreateTaskAsync(new(){AgreementId=agreement,CommitteeId=fixture.MediaCommittee,UserId=fixture.MediaMember,Title="QA sponsor poster"});
        var obligation=await db.SponsorObligations.SingleAsync(x=>x.WorkItemId==taskId);
        var id=await Media(db,fixture.SponsorLeader).SaveRequestAsync(new(){SponsorObligationId=obligation.Id,Title="QA sponsor design",ContentType=MediaContentType.Poster});var request=await db.MediaRequests.SingleAsync(x=>x.Id==id);
        var task=await db.WorkItems.Include(x=>x.Assignments).SingleAsync(x=>x.Id==taskId);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Work(db,fixture.MediaMember).ChangeWorkStatusAsync(taskId,task.Version,WorkStatus.Completed));
        await Approve(db,request);await Assert.ThrowsAsync<BusinessRuleException>(()=>Work(db,fixture.MediaMember).ChangeWorkStatusAsync(taskId,task.Version,WorkStatus.Completed));
        obligation.Evidence="QA final design verified";await db.SaveChangesAsync();await Work(db,fixture.MediaMember).ChangeWorkStatusAsync(taskId,task.Version,WorkStatus.Completed);Assert.Equal(WorkStatus.Completed,task.Status);
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Sponsor(db,fixture.MediaMember).SaveObligationEvidenceAsync(obligation.Id,obligation.Version,""));
        await Media(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=request.Id,Version=request.Version,Description="QA sponsor revision"});Assert.Equal(WorkStatus.InReview,task.Status);Assert.Null(task.CompletedAt);
        Assert.Equal(1,await db.WorkItems.CountAsync(x=>x.Id==taskId));
    }
    [Fact]public async Task Cancelled_media_request_cannot_submit_upload_or_review_a_draft()
    {
        await using var db=fixture.OpenDb();var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var request=await Request(db,e);var version=await Draft(db,request);
        db.Documents.Add(new(){MediaContentVersionId=version.Id,OriginalName="draft.png",StorageKey=Guid.NewGuid().ToString("N")+".png",ContentType="image/png",Size=8});await db.SaveChangesAsync();
        await Media(db,fixture.Admin).TransitionAsync(request.Id,request.Version,MediaStage.Cancelled,"QA cancelled");
        await Assert.ThrowsAsync<BusinessRuleException>(()=>MediaAccess(db,fixture.MediaMember).RequireVersionUploadAsync(version.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.MediaMember).SubmitVersionAsync(version.Id,request.Version));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.Admin).ReviewAsync(version.Id,request.Version,MediaReviewDecision.Comment,"Should fail"));
        Assert.Equal(MediaStage.Cancelled,request.Stage);Assert.Equal(MediaReviewStatus.Draft,version.ReviewStatus);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Archived_source_event_or_team_blocks_assigned_designer_mutations(bool teamSource)
    {
        await using var db=fixture.OpenDb();MediaRequest request;CompetitionTeam? team=null;ClubEvent? parent=null;
        if(teamSource){team=await Team(db);var id=await Media(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=team.Id,Title="QA team archive guard"});request=await db.MediaRequests.SingleAsync(x=>x.Id==id);}
        else{var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());request=await Request(db,e);parent=await db.Events.SingleAsync(x=>x.Id==e);}
        var version=await Draft(db,request);if(team!=null)team.IsArchived=true;else parent!.IsArchived=true;await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(()=>MediaAccess(db,fixture.MediaMember).RequireVersionUploadAsync(version.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=request.Id,Version=request.Version,Description="Must fail"}));
        await Assert.ThrowsAsync<BusinessRuleException>(()=>Media(db,fixture.Admin).ReviewAsync(version.Id,request.Version,MediaReviewDecision.Comment,"Must fail"));
    }
    [Fact]public async Task Actual_new_team_captain_can_review_and_removed_old_captain_loses_source_access()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var id=await Media(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=team.Id,Title="QA captain transfer"});
        team.CaptainId=fixture.MediaOther;(await db.CompetitionTeamMembers.SingleAsync(x=>x.TeamId==team.Id&&x.UserId==fixture.Outsider)).IsActive=false;await db.SaveChangesAsync();
        Assert.Equal(id,(await MediaAccess(db,fixture.MediaOther).RequireRequestAsync(id,false)).Id);
        Assert.Equal(id,(await MediaAccess(db,fixture.MediaOther).RequireReviewerAsync(id)).Id);
        await Assert.ThrowsAsync<AccessDeniedException>(()=>MediaAccess(db,fixture.Outsider).RequireRequestAsync(id,false));
    }
    [Fact]public async Task Obligation_source_creator_loses_read_access_after_scoped_membership_revocation()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var need=await Sponsor(db,fixture.Outsider).SaveRequestAsync(new(){CompetitionTeamId=team.Id,Title="QA revocation support",Target=1000,Unit="TRY"});var(agreement,_)=await Agreement(db,[need]);
        var taskId=await Sponsor(db,fixture.SponsorLeader).CreateTaskAsync(new(){AgreementId=agreement,CommitteeId=fixture.MediaCommittee,UserId=fixture.MediaMember,Title="QA source revocation"});
        var obligation=await db.SponsorObligations.SingleAsync(x=>x.WorkItemId==taskId);var id=await Media(db,fixture.SponsorLeader).SaveRequestAsync(new(){SponsorObligationId=obligation.Id,Title="QA revoke source creator"});
        var membership=await db.Memberships.SingleAsync(x=>x.UserId==fixture.SponsorLeader&&x.CommitteeId==fixture.CommitteeB&&x.TermId==fixture.Term);
        db.Memberships.Remove(membership);await db.SaveChangesAsync();
        try{await Assert.ThrowsAsync<AccessDeniedException>(()=>MediaAccess(db,fixture.SponsorLeader).RequireRequestAsync(id,false));}
        finally{db.Memberships.Add(membership);await db.SaveChangesAsync();}
        var request=await db.MediaRequests.SingleAsync(x=>x.Id==id);await Media(db,fixture.Admin).AssignAsync(id,request.Version,[fixture.MediaMember]);
        await Sources(db,fixture.MediaMember).RequireAsync(new(SponsorObligationId:obligation.Id),false);
        var destinationMembership=await db.Memberships.SingleAsync(x=>x.UserId==fixture.MediaMember&&x.CommitteeId==fixture.MediaCommittee&&x.TermId==fixture.Term);
        db.Memberships.Remove(destinationMembership);await db.SaveChangesAsync();
        try
        {
            await Assert.ThrowsAsync<AccessDeniedException>(()=>Sources(db,fixture.MediaMember).RequireAsync(new(SponsorObligationId:obligation.Id),false));
            await Assert.ThrowsAsync<AccessDeniedException>(()=>MediaAccess(db,fixture.MediaMember).RequireRequestAsync(id,false));
        }
        finally{db.Memberships.Add(destinationMembership);await db.SaveChangesAsync();}
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Inactive_source_or_media_destination_committee_blocks_album_writes(bool destination)
    {
        await using var db=fixture.OpenDb();await Routing(db);var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var album=await Media(db,fixture.Leader).AddAlbumAsync(new(){EventId=e,Title="QA private archive"});
        var committee=await db.Committees.SingleAsync(x=>x.Id==(destination?fixture.MediaCommittee:fixture.CommitteeA));committee.IsActive=false;await db.SaveChangesAsync();
        try{await Assert.ThrowsAsync<BusinessRuleException>(()=>MediaAccess(db,fixture.Leader).RequireAlbumAsync(album,true));}
        finally{committee.IsActive=true;await db.SaveChangesAsync();}
    }
    [Fact]public async Task Http_competition_creation_accepts_blank_optional_form_fields()
    {
        await using var db=fixture.OpenDb();await Routing(db);var category=new CompetitionCategory{Name="QA HTTP "+Guid.NewGuid(),NormalizedName=Guid.NewGuid().ToString()};db.CompetitionCategories.Add(category);await db.SaveChangesAsync();
        using var client=await fixture.LoginAsync("member");var token=await ClubFixture.TokenAsync(client,"/Competition/Edit");
        var fields=new Dictionary<string,string>{{"__RequestVerificationToken",token},{"Id",""},{"Title","QA blank optional competition"},{"Organizer","Fictional organizer"},{"CommitteeId",fixture.CommitteeA.ToString()},{"TermId",fixture.Term.ToString()},{"CategoryId",category.Id.ToString()},{"ResearchOwnerId",fixture.Member.ToString()},{"MinimumTeamSize","1"},{"MaximumTeamSize","5"},{"Currency","TRY"},{"Mode","Physical"}};
        foreach(var key in new[]{"Description","Country","City","ParticipationConditions","Rewards","RequiredSkills","SuggestedTechnologies","ResearchNotes"})fields[key]="";
        var response=await client.PostAsync("/Competition/Edit",new FormUrlEncodedContent(fields));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var id=Guid.Parse(response.Headers.Location!.OriginalString.Split('/').Last());var entity=await db.Competitions.SingleAsync(x=>x.Id==id);Assert.Equal("",entity.Description);Assert.Equal("",entity.ResearchNotes);
    }
    [Fact]public async Task Http_team_creation_accepts_blank_optional_form_fields()
    {
        await using var db=fixture.OpenDb();var existing=await Team(db);existing.Competition.Status=CompetitionStatus.Approved;await db.SaveChangesAsync();
        using var client=await fixture.LoginAsync("leader");var token=await ClubFixture.TokenAsync(client,"/Competition/TeamEdit?competitionId="+existing.CompetitionId);
        var fields=new Dictionary<string,string>{{"__RequestVerificationToken",token},{"Id",""},{"CompetitionId",existing.CompetitionId.ToString()},{"Name","QA blank optional team"},{"CaptainId",fixture.Member.ToString()},{"Currency","TRY"}};
        foreach(var key in new[]{"Mentor","ProjectName","ProjectDescription","Technologies","EquipmentNeeds","SponsorshipNeeds","PreparationNotes"})fields[key]="";
        var response=await client.PostAsync("/Competition/TeamEdit",new FormUrlEncodedContent(fields));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        var id=Guid.Parse(response.Headers.Location!.OriginalString.Split('/').Last());var entity=await db.CompetitionTeams.SingleAsync(x=>x.Id==id);Assert.Equal("",entity.ProjectDescription);Assert.Equal("",entity.PreparationNotes);
    }
    [Fact]public async Task Http_team_captain_can_open_create_and_reopen_shared_task_form()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);using var client=await fixture.LoginAsync("outsider");
        var token=await ClubFixture.TokenAsync(client,"/Work/Edit?competitionTeamId="+team.Id);
        var response=await client.PostAsync("/Work/Edit",new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"]=token,["Title"]="QA HTTP team preparation",["Description"]="",
            ["CompetitionTeamId"]=team.Id.ToString(),["CommitteeId"]=team.CommitteeId.ToString(),["TermId"]=team.TermId.ToString(),
            ["AssigneeIds"]=fixture.MediaOther.ToString(),["Priority"]="Normal",["DueAt"]=DateTime.Today.AddDays(1).AddHours(18).ToString("yyyy-MM-ddTHH:mm",System.Globalization.CultureInfo.InvariantCulture)
        }));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);var id=Guid.Parse(response.Headers.Location!.OriginalString.Split('/').Last());
        var task=await db.WorkItems.Include(x=>x.Assignments).SingleAsync(x=>x.Id==id);Assert.Equal(team.Id,task.CompetitionTeamId);Assert.Equal("",task.Description);Assert.Equal(fixture.MediaOther,Assert.Single(task.Assignments).UserId);
        Assert.False(await db.Memberships.AnyAsync(x=>x.UserId==fixture.Outsider&&x.CommitteeId==fixture.CommitteeA));
        Assert.False(string.IsNullOrEmpty(await ClubFixture.TokenAsync(client,"/Work/Edit?id="+id)));
    }
    [Fact]public async Task Http_typed_media_request_derives_scope_when_general_scope_form_fields_are_blank()
    {
        await using var db=fixture.OpenDb();await Routing(db);var eventId=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());using var client=await fixture.LoginAsync("leader");
        var token=await ClubFixture.TokenAsync(client,"/Media/RequestEdit?eventId="+eventId);
        var response=await client.PostAsync("/Media/SaveRequest",new FormUrlEncodedContent(new Dictionary<string,string>
        {
            ["__RequestVerificationToken"]=token,["EventId"]=eventId.ToString(),["SourceCommitteeId"]="",["TermId"]="",
            ["OperationKey"]=Guid.NewGuid().ToString(),["Title"]="QA HTTP typed event design",["Description"]="",["Format"]="",["Audience"]="",
            ["RequiredInformation"]="",["References"]="",["LogoRequirements"]="",["ContentType"]="Poster",["Priority"]="2",["IsRequired"]="true"
        }));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);var id=Guid.Parse(response.Headers.Location!.OriginalString.Split('/').Last());
        var request=await db.MediaRequests.SingleAsync(x=>x.Id==id);Assert.Equal(eventId,request.EventId);Assert.Equal(fixture.CommitteeA,request.SourceCommitteeId);Assert.Equal(fixture.Term,request.TermId);Assert.Equal(fixture.MediaCommittee,request.CommitteeId);Assert.Equal("",request.Description);
    }
    [Fact]public async Task Http_Turkish_culture_search_keeps_ASCII_i_titles_visible_in_media_and_competition()
    {
        await using var db=fixture.OpenDb();var team=await Team(db);var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());var request=await Request(db,e);
        request.Title="Fictional Kanban QA "+Guid.NewGuid().ToString("N");team.Competition.Title="Fictional Competition QA "+Guid.NewGuid().ToString("N");await db.SaveChangesAsync();
        using var client=await fixture.LoginAsync("leader");client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("tr-TR");
        var media=await client.GetAsync("/Media/Board?q="+Uri.EscapeDataString(request.Title));Assert.Equal(HttpStatusCode.OK,media.StatusCode);
        Assert.Contains("href=\"/Media/Details/"+request.Id+"\"",await media.Content.ReadAsStringAsync());
        var competitions=await client.GetAsync("/Competition/List?q="+Uri.EscapeDataString(team.Competition.Title));Assert.Equal(HttpStatusCode.OK,competitions.StatusCode);
        Assert.Contains("href=\"/Competition/Details/"+team.CompetitionId+"\"",await competitions.Content.ReadAsStringAsync());
    }
    private sealed class NoPush:INotificationPush{public Task SendAsync(Guid userId,CancellationToken ct=default)=>Task.CompletedTask;}
}
