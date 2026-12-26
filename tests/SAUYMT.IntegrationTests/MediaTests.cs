using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Competitions;
using SAUYMT.Application.Integration;
using SAUYMT.Application.Media;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Infrastructure.Persistence;
namespace SAUYMT.IntegrationTests;
[Collection("postgres")]
public sealed class MediaTests(ClubFixture fixture)
{
 IClubAccess Access(ClubDbContext db,Guid user)=>fixture.Access(db,user,user==fixture.Admin?ClubRoles.SuperAdmin:ClubRoles.Member);
 Phase3SourceAccess Sources(ClubDbContext db,IClubAccess a)=>new(db,a,new CompetitionAccess(db,a),new SponsorshipAccess(db,a));
 MediaAccess Permissions(ClubDbContext db,Guid user){var a=Access(db,user);return new(db,a,Sources(db,a));}
 MediaOperations Ops(ClubDbContext db,Guid user) {var a=Access(db,user);var s=Sources(db,a);return new(db,a,new(db,a,s),s,new Phase3WorkflowHooks(db,db,TimeProvider.System),TimeProvider.System,new NoPush());}
 async Task<MediaRequest> Request(ClubDbContext db,bool board=false,MediaContentType type=MediaContentType.Poster) {
  var committee=await db.Committees.SingleAsync(c=>c.Id==fixture.MediaCommittee);committee.IsMedia=true;await db.SaveChangesAsync();
  var e=await fixture.Operations(db).SaveEventAsync(fixture.EventInput());
  var id=await Ops(db,fixture.Leader).SaveRequestAsync(new(){EventId=e,Title="Fictional media "+Guid.NewGuid(),RequiresBoardApproval=board,ContentType=type});
  return await db.MediaRequests.SingleAsync(r=>r.Id==id);
 }
 async Task<MediaContentVersion> Draft(ClubDbContext db,MediaRequest r) {
  await Ops(db,fixture.Admin).AssignAsync(r.Id,r.Version,[fixture.MediaMember,fixture.MediaMember]);
  var id=await Ops(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=r.Id,Version=r.Version,Description="Fictional design"});
  var v=await db.MediaContentVersions.SingleAsync(v=>v.Id==id);
  db.Documents.Add(new Document{MediaContentVersionId=id,OriginalName="fictional.png",StorageKey="test-"+Guid.NewGuid().ToString("N"),ContentType="image/png",Size=8});await db.SaveChangesAsync();
  return v;
 }
 async Task<MediaContentVersion> Approved(ClubDbContext db,MediaRequest r) {
  var v=await Draft(db,r);await Ops(db,fixture.MediaMember).SubmitVersionAsync(v.Id,r.Version);
  await Ops(db,fixture.Leader).ReviewAsync(v.Id,r.Version,MediaReviewDecision.Approve,"Source approved");return v;
 }
 [Fact]public async Task Requests_replay_without_duplicate_rows_or_notifications_and_source_is_immutable() {
  await using var db=fixture.OpenDb();var r=await Request(db);
  var input=new MediaRequestInput{EventId=r.EventId,Title="Replay",OperationKey=Guid.NewGuid()};
  var id=await Ops(db,fixture.Leader).SaveRequestAsync(input);var count=await db.Notifications.CountAsync(n=>n.Link=="/Media/Details/"+id);
  Assert.Equal(id,await Ops(db,fixture.Leader).SaveRequestAsync(input));Assert.Equal(count,await db.Notifications.CountAsync(n=>n.Link=="/Media/Details/"+id));
  Assert.Equal(1,await db.MediaRequests.CountAsync(x=>x.OperationKey==input.OperationKey));
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db,fixture.Outsider).SaveRequestAsync(new(){EventId=r.EventId,Title="Forbidden"}));
 }
 [Fact]public async Task Assigned_designer_has_access_but_unassigned_media_peer_and_outsider_do_not() {
  await using var db=fixture.OpenDb();var r=await Request(db);await Ops(db,fixture.Admin).AssignAsync(r.Id,r.Version,[fixture.MediaMember]);
  Assert.Equal(r.Id,(await Permissions(db,fixture.MediaMember).RequireRequestAsync(r.Id,true)).Id);
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Permissions(db,fixture.MediaOther).RequireRequestAsync(r.Id,false));
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Permissions(db,fixture.Outsider).RequireRequestAsync(r.Id,false));
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db,fixture.MediaMember).AssignAsync(r.Id,r.Version,[fixture.MediaOther]));
  Assert.Equal(1,await db.MediaRequestAssignments.CountAsync(a=>a.MediaRequestId==r.Id));
 }
 [Fact]public async Task Revision_preserves_files_and_exact_reviews_without_approving_new_version() {
  await using var db=fixture.OpenDb();var r=await Request(db);var v1=await Draft(db,r);
  await Ops(db,fixture.MediaMember).SubmitVersionAsync(v1.Id,r.Version);
  await Assert.ThrowsAsync<BusinessRuleException>(()=>Permissions(db,fixture.MediaMember).RequireVersionUploadAsync(v1.Id));
  await Ops(db,fixture.Leader).ReviewAsync(v1.Id,r.Version,MediaReviewDecision.RequestRevision,"Update contrast");
  var id=await Ops(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=r.Id,Version=r.Version,Description="V2",RevisionNotes="Contrast corrected"});
  Assert.Null(r.ApprovedVersionId);Assert.Equal(MediaReviewStatus.RevisionRequested,v1.ReviewStatus);
  Assert.Equal(2,await db.MediaContentVersions.CountAsync(v=>v.MediaRequestId==r.Id));Assert.True(await db.Documents.AnyAsync(d=>d.MediaContentVersionId==v1.Id));
  var v2=await db.MediaContentVersions.SingleAsync(v=>v.Id==id);Assert.Equal(2,v2.Number);Assert.Equal(MediaReviewStatus.Draft,v2.ReviewStatus);
  await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db,fixture.Leader).ReviewAsync(v1.Id,r.Version,MediaReviewDecision.Approve,"Old version"));
 }
 [Fact]public async Task New_revision_invalidates_final_approval_and_postpones_unpublished_platform_plans() {
  await using var db=fixture.OpenDb();var r=await Request(db);var approved=await Approved(db,r);
  var planId=await Ops(db,fixture.Admin).SavePlanAsync(new(){MediaRequestId=r.Id,ParentVersion=r.Version,MediaContentVersionId=approved.Id,Platform=PublishingPlatform.Instagram,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddDays(1)),ResponsibleId=fixture.MediaMember});
  var newId=await Ops(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=r.Id,Version=r.Version,Description="New final"});
  Assert.Null(r.ApprovedVersionId);var plan=await db.MediaPublishingPlans.SingleAsync(p=>p.Id==planId);Assert.Equal(PublishingStatus.Postponed,plan.Status);
  await Assert.ThrowsAsync<BusinessRuleException>(()=>Ops(db,fixture.Admin).SavePlanAsync(new(){Id=plan.Id,Version=plan.Version,MediaRequestId=r.Id,ParentVersion=r.Version,MediaContentVersionId=approved.Id,Platform=PublishingPlatform.Instagram,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow),ResponsibleId=fixture.MediaMember,Status=PublishingStatus.Published,PublishedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddMinutes(-1)),PublishedUrl="https://example.test/post"}));
  Assert.NotEqual(approved.Id,newId);
 }
 [Fact]public async Task Board_required_design_needs_a_separate_board_decision_and_is_version_specific() {
  await using var db=fixture.OpenDb();var r=await Request(db,true);var v=await Draft(db,r);await Ops(db,fixture.MediaMember).SubmitVersionAsync(v.Id,r.Version);
  await Ops(db,fixture.Leader).ReviewAsync(v.Id,r.Version,MediaReviewDecision.Approve,"Source approved");
  Assert.Equal(MediaReviewStatus.AwaitingBoard,v.ReviewStatus);Assert.Null(r.ApprovedVersionId);
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Ops(db,fixture.Leader).ReviewAsync(v.Id,r.Version,MediaReviewDecision.BoardApprove,"Bypass"));
  await Ops(db,fixture.Admin).ReviewAsync(v.Id,r.Version,MediaReviewDecision.BoardApprove,"Board approved");
  Assert.Equal(v.Id,r.ApprovedVersionId);Assert.Equal(2,await db.MediaReviews.CountAsync(x=>x.MediaContentVersionId==v.Id));
 }
 [Fact]public async Task Publication_requires_approved_version_and_actual_proof_and_drives_checklist() {
  await using var db=fixture.OpenDb();var r=await Request(db,type:MediaContentType.Announcement);var v=await Approved(db,r);
  var checklist=await db.ChecklistItems.SingleAsync(i=>i.EventId==r.EventId&&i.MediaKind==SAUYMT.Domain.Events.MediaChecklistKind.AnnouncementPublished);
  Assert.Equal(SAUYMT.Domain.Events.ChecklistStatus.Pending,checklist.Status);
  var p=await Ops(db,fixture.Admin).SavePlanAsync(new(){MediaRequestId=r.Id,ParentVersion=r.Version,MediaContentVersionId=v.Id,Platform=PublishingPlatform.LinkedIn,ResponsibleId=fixture.MediaMember,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddDays(1))});
  var plan=await db.MediaPublishingPlans.SingleAsync(x=>x.Id==p);
  await Ops(db,fixture.Admin).SavePlanAsync(new(){Id=p,Version=plan.Version,MediaRequestId=r.Id,ParentVersion=r.Version,MediaContentVersionId=v.Id,Platform=PublishingPlatform.LinkedIn,ResponsibleId=fixture.MediaMember,PlannedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddDays(1)),Status=PublishingStatus.Published,PublishedAt=ClubTime.Local(DateTimeOffset.UtcNow.AddMinutes(-1)),PublishedUrl="https://example.test/post/fictional"});
  Assert.Equal(MediaStage.Published,r.Stage);Assert.Equal(SAUYMT.Domain.Events.ChecklistStatus.Completed,checklist.Status);
 }
 [Fact]public async Task Immutable_file_upload_and_private_download_are_enforced_through_real_http() {
  await using var db=fixture.OpenDb();var r=await Request(db);await Ops(db,fixture.Admin).AssignAsync(r.Id,r.Version,[fixture.MediaMember]);
  var vId=await Ops(db,fixture.MediaMember).AddVersionAsync(new(){MediaRequestId=r.Id,Version=r.Version,Description="HTTP design"});
  using var designer=await fixture.LoginAsync("media");var token=await ClubFixture.TokenAsync(designer,"/Media/Details/"+r.Id);
  using var multipart=new MultipartFormDataContent();multipart.Add(new StringContent(vId.ToString()),"mediaContentVersionId");multipart.Add(new StringContent(token),"__RequestVerificationToken");
  var bytes=new ByteArrayContent(new byte[]{137,80,78,71,13,10,26,10});bytes.Headers.ContentType=new MediaTypeHeaderValue("image/png");multipart.Add(bytes,"file","fictional.png");
  var uploaded=await designer.PostAsync("/Documents/Upload",multipart);Assert.Equal(HttpStatusCode.Redirect,uploaded.StatusCode);
  db.ClearTracking();var doc=await db.Documents.SingleAsync(d=>d.MediaContentVersionId==vId);
  using var outsider=await fixture.LoginAsync("outsider");var forbidden=await outsider.GetAsync("/Documents/Download/"+doc.Id);Assert.Equal(HttpStatusCode.Redirect,forbidden.StatusCode);Assert.Contains("/Account/Denied",forbidden.Headers.Location!.ToString());
  var allowed=await designer.GetAsync("/Documents/Download/"+doc.Id);Assert.Equal(HttpStatusCode.OK,allowed.StatusCode);
  var parent=await db.MediaRequests.SingleAsync(x=>x.Id==r.Id);await Ops(db,fixture.MediaMember).SubmitVersionAsync(vId,parent.Version);
  using var again=new MultipartFormDataContent();again.Add(new StringContent(vId.ToString()),"mediaContentVersionId");again.Add(new StringContent(await ClubFixture.TokenAsync(designer,"/Media/Details/"+r.Id)),"__RequestVerificationToken");
  var file=new ByteArrayContent(new byte[]{137,80,78,71,13,10,26,10});file.Headers.ContentType=new MediaTypeHeaderValue("image/png");again.Add(file,"file","replacement.png");
  var denied=await designer.PostAsync("/Documents/Upload",again);Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);
 }
 [Fact]public async Task Assignment_does_not_survive_revoked_destination_membership() {
  await using var db=fixture.OpenDb();var r=await Request(db);await Ops(db,fixture.Admin).AssignAsync(r.Id,r.Version,[fixture.MediaMember]);
  var membership=await db.Memberships.SingleAsync(m=>m.UserId==fixture.MediaMember&&m.CommitteeId==fixture.MediaCommittee&&m.TermId==fixture.Term);
  db.Memberships.Remove(membership);await db.SaveChangesAsync();
  try {
   await Assert.ThrowsAsync<AccessDeniedException>(()=>Permissions(db,fixture.MediaMember).RequireRequestAsync(r.Id,false));
   await Assert.ThrowsAsync<AccessDeniedException>(()=>Permissions(db,fixture.MediaMember).RequireRequestAsync(r.Id,true));
  } finally {db.Memberships.Add(membership);await db.SaveChangesAsync();}
 }
 [Fact]public async Task Private_album_files_use_actual_event_scope_and_default_to_private() {
  await using var db=fixture.OpenDb();var r=await Request(db);
  var albumId=await Ops(db,fixture.Leader).AddAlbumAsync(new(){EventId=r.EventId!.Value,Title="Fictional private album"});
  var album=await db.MediaAlbums.SingleAsync(a=>a.Id==albumId);
  var itemId=await Ops(db,fixture.Leader).AddAlbumItemAsync(new(){AlbumId=albumId,Version=album.Version,Title="Fictional photo"});
  var item=await db.MediaAlbumItems.SingleAsync(i=>i.Id==itemId);Assert.Equal(PublicationEligibility.Private,item.PublicationEligibility);
  await Assert.ThrowsAsync<AccessDeniedException>(()=>Permissions(db,fixture.Outsider).RequireAlbumItemAsync(itemId,false));
  Assert.Equal(albumId,(await Permissions(db,fixture.Leader).RequireAlbumItemAsync(itemId,true)).AlbumId);
 }

 private sealed class NoPush : INotificationPush {public Task SendAsync(Guid id,CancellationToken ct=default)=>Task.CompletedTask;}
}





