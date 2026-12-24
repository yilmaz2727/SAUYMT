using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Application.Integration;
using SAUYMT.Application.Operations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Media;
namespace SAUYMT.Application.Media;
public sealed class MediaOperations(IMediaDbContext db,IClubAccess access,MediaAccess permissions,IPhase3SourceAccess sources,IPhase3WorkflowHooks hooks,TimeProvider clock,INotificationPush push)
{
 readonly HashSet<Guid> recipients=[];
 static void Validate(object x)=>Validator.ValidateObject(x,new ValidationContext(x),true);
 static DateTimeOffset? Utc(DateTime? x)=>x.HasValue?ClubTime.ToUtc(x.Value):null;
 static string Text(string? x)=>x?.Trim()??"";
 void Change(MediaRequest x,MediaStage next,string reason) {
  if(x.Stage==next)return;db.MediaStatusHistories.Add(new(){MediaRequestId=x.Id,From=x.Stage,To=next,ActorId=access.UserId,Reason=reason});x.Stage=next;x.UpdatedAt=clock.GetUtcNow();
 }
 async Task NotifyAsync(MediaRequest x,string title,string key,CancellationToken ct) {
  var leaders=await db.Memberships.Where(m=>m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId&&m.IsLeader&&m.User.IsActive).Select(m=>m.UserId).ToListAsync(ct);
  foreach(var user in leaders.Concat(x.Assignments.Select(a=>a.UserId)).Append(x.RequestedById).Distinct()) {
   if(await db.Notifications.AnyAsync(n=>n.UserId==user&&n.DeduplicationKey==key,ct))continue;
   db.Notifications.Add(new(){UserId=user,Title=title,Link="/Media/Details/"+x.Id,DeduplicationKey=key});recipients.Add(user);
  }
 }
 async Task SaveAsync(MediaRequest x,CancellationToken ct) {
  await db.SaveChangesAsync(ct);await hooks.MediaChangedAsync(x.Id,ct);await db.SaveChangesAsync(ct);
 }
 async Task PushAsync(CancellationToken ct) {foreach(var user in recipients)await push.SendAsync(user,ct);recipients.Clear();}
 public async Task<Guid> SaveRequestAsync(MediaRequestInput input,CancellationToken ct=default) {
  Validate(input);if(!Enum.IsDefined(input.ContentType)||input.OperationKey==Guid.Empty)throw new BusinessRuleException("İçerik türü veya işlem anahtarı geçersiz.");
  var source=new Phase3Source(input.EventId,input.CompetitionId,input.CompetitionTeamId,input.SponsorshipAgreementId,input.SponsorObligationId,input.AnnouncementId,
   input.SourceCommitteeId==Guid.Empty?null:input.SourceCommitteeId,input.TermId==Guid.Empty?null:input.TermId);
  // Typed sources own their scope. General committee/term is only supplied for general content.
  if(new Guid?[]{input.EventId,input.CompetitionId,input.CompetitionTeamId,input.SponsorshipAgreementId,input.SponsorObligationId,input.AnnouncementId}.Any(x=>x.HasValue))
   source=source with {GeneralCommitteeId=null,GeneralTermId=null};
  var scope=await sources.RequireAsync(source,true,ct);
  await using var tx=await db.BeginTransactionAsync(ct);
  MediaRequest x;
  if(input.Id==Guid.Empty) {
   var existing=await db.MediaRequests.SingleOrDefaultAsync(r=>r.OperationKey==input.OperationKey,ct);
   if(existing!=null) {await permissions.RequireRequestAsync(existing.Id,false,ct);return existing.Id;}
   var destination=await db.Committees.Where(c=>c.IsMedia&&c.IsActive).Select(c=>c.Id).SingleOrDefaultAsync(ct);
   if(destination==Guid.Empty)throw new BusinessRuleException("Aktif medya komitesi yapılandırılmalıdır.");
   if(!await db.Terms.AnyAsync(t=>t.Id==scope.TermId&&!t.IsArchived,ct))throw new BusinessRuleException("Arşivlenmiş dönem değiştirilemez.");
   x=new(){CommitteeId=destination,SourceCommitteeId=scope.CommitteeId,TermId=scope.TermId,RequestedById=access.UserId,
    EventId=input.EventId,CompetitionId=input.CompetitionId,CompetitionTeamId=input.CompetitionTeamId,
    SponsorshipAgreementId=input.SponsorshipAgreementId,SponsorObligationId=input.SponsorObligationId,AnnouncementId=input.AnnouncementId,OperationKey=input.OperationKey};
   db.MediaRequests.Add(x);
  } else {
   x=await permissions.RequireReviewerAsync(input.Id,ct);ClubOperations.MatchVersion(x,input.Version);
   if(x.SourceCommitteeId!=scope.CommitteeId||x.TermId!=scope.TermId||MediaAccess.Source(x)!=source)throw new BusinessRuleException("Talep kaynağı değiştirilemez.");
   if(x.Stage is MediaStage.Published or MediaStage.Cancelled)throw new BusinessRuleException("Sonuçlanmış talep değiştirilemez.");
   if(x.RequiresBoardApproval&&!input.RequiresBoardApproval&&!access.IsBoard)throw new AccessDeniedException();
   if(x.ApprovedVersionId.HasValue) {x.ApprovedVersionId=null;Change(x,MediaStage.Revision,"Talep gereksinimleri değişti; yeniden onay gerekiyor.");}
  }
  x.Title=Text(input.Title);x.Description=Text(input.Description);x.ContentType=input.ContentType;x.Format=Text(input.Format);
  x.RequiredInformation=Text(input.RequiredInformation);x.References=Text(input.References);x.LogoRequirements=Text(input.LogoRequirements);
  x.Audience=Text(input.Audience);x.Priority=input.Priority;x.DueAt=Utc(input.DueAt);x.ReviewDueAt=Utc(input.ReviewDueAt);x.DesiredPublishAt=Utc(input.DesiredPublishAt);
  x.IsRequired=input.IsRequired;x.RequiresBoardApproval=input.RequiresBoardApproval;
  if(x.ReviewDueAt>x.DueAt)throw new BusinessRuleException("İnceleme tarihi teslim tarihinden sonra olamaz.");
  await NotifyAsync(x,"Medya talebi: "+x.Title,"media-request:"+x.Id+":"+Guid.NewGuid(),ct);
  await SaveAsync(x,ct);await tx.CommitAsync(ct);await PushAsync(ct);return x.Id;
 }
 public async Task AssignAsync(Guid id,Guid version,IEnumerable<Guid> userIds,CancellationToken ct=default) {
  await using var tx=await db.BeginTransactionAsync(ct);var x=await permissions.RequireManagerAsync(id,ct);ClubOperations.MatchVersion(x,version);
  if(x.Stage is MediaStage.Cancelled or MediaStage.Published)throw new BusinessRuleException("Sonuçlanmış talebe sorumlu atanamaz.");
  var users=userIds.Distinct().ToList();if(users.Count==0)throw new BusinessRuleException("En az bir sorumlu seçin.");
  foreach(var user in users)await permissions.MemberAsync(user,x,ct);
  foreach(var old in x.Assignments.Where(a=>!users.Contains(a.UserId)).ToArray()) {db.MediaRequestAssignments.Remove(old);x.Assignments.Remove(old);}
  foreach(var user in users.Except(x.Assignments.Select(a=>a.UserId)).ToArray()){var assignment=new MediaRequestAssignment{MediaRequestId=x.Id,UserId=user};db.MediaRequestAssignments.Add(assignment);x.Assignments.Add(assignment);}
  if(x.Stage is MediaStage.New or MediaStage.Reviewing)Change(x,MediaStage.Assigned,"Sorumlular atandı.");
  x.UpdatedAt=clock.GetUtcNow();await NotifyAsync(x,"Medya sorumluluğu atandı: "+x.Title,"media-assign:"+x.Id+":"+Guid.NewGuid(),ct);
  await SaveAsync(x,ct);await tx.CommitAsync(ct);await PushAsync(ct);
 }
 public async Task TransitionAsync(Guid id,Guid version,MediaStage next,string? reason,CancellationToken ct=default) {
  await using var tx=await db.BeginTransactionAsync(ct);var x=await permissions.RequireRequestAsync(id,true,ct);ClubOperations.MatchVersion(x,version);
  MediaRules.RequireTransition(x.Stage,next);
  if(next is MediaStage.Approved or MediaStage.Scheduled or MediaStage.Published or MediaStage.PendingReview or MediaStage.Revision)
   throw new BusinessRuleException("Bu durum tasarım inceleme veya paylaşım işlemi üzerinden güncellenir.");
  if(next is MediaStage.Assigned or MediaStage.Cancelled or MediaStage.Reviewing&&!await permissions.CanManageAsync(x,ct))throw new AccessDeniedException();
  if(next==MediaStage.Designing&&x.Assignments.Count==0)throw new BusinessRuleException("Önce sorumlu atayın.");
  Change(x,next,Text(reason));await SaveAsync(x,ct);await tx.CommitAsync(ct);
 }
 public async Task<Guid> AddVersionAsync(MediaVersionInput input,CancellationToken ct=default) {
  Validate(input);await using var tx=await db.BeginTransactionAsync(ct);
  var x=await permissions.RequireRequestAsync(input.MediaRequestId,true,ct);ClubOperations.MatchVersion(x,input.Version);
  if(x.Stage is MediaStage.Cancelled or MediaStage.Published or MediaStage.New or MediaStage.Reviewing)
   throw new BusinessRuleException("Talep tasarım aşamasında olmalıdır.");
  var n=(await db.MediaContentVersions.Where(v=>v.MediaRequestId==x.Id).MaxAsync(v=>(int?)v.Number,ct)??0)+1;
  var version=new MediaContentVersion{MediaRequestId=x.Id,Number=n,UploadedById=access.UserId,Description=Text(input.Description),RevisionNotes=Text(input.RevisionNotes)};
  db.MediaContentVersions.Add(version);x.ApprovedVersionId=null;
  foreach(var plan in await db.MediaPublishingPlans.Where(p=>p.MediaRequestId==x.Id&&p.Status!=PublishingStatus.Published&&p.Status!=PublishingStatus.Cancelled).ToListAsync(ct))
   plan.Status=PublishingStatus.Postponed;
  Change(x,MediaStage.Designing,"V"+n+" oluşturuldu; yeni dosyaları bu versiyona yükleyin.");x.UpdatedAt=clock.GetUtcNow();
  await SaveAsync(x,ct);await tx.CommitAsync(ct);return version.Id;
 }
 public async Task SubmitVersionAsync(Guid id,Guid version,CancellationToken ct=default) {
  await using var tx=await db.BeginTransactionAsync(ct);var v=await permissions.RequireVersionUploadAsync(id,ct);
  var x=await permissions.RequireRequestAsync(v.MediaRequestId,true,ct);ClubOperations.MatchVersion(x,version);
  if(!await db.Documents.AnyAsync(d=>EF.Property<Guid?>(d,"MediaContentVersionId")==id,ct))throw new BusinessRuleException("İnceleme için en az bir dosya yükleyin.");
  v.ReviewStatus=MediaReviewStatus.Pending;Change(x,MediaStage.PendingReview,"V"+v.Number+" incelemeye gönderildi.");
  await NotifyAsync(x,"Tasarım inceleme bekliyor: "+x.Title,"media-submit:"+v.Id,ct);
  await SaveAsync(x,ct);await tx.CommitAsync(ct);await PushAsync(ct);
 }
 public async Task ReviewAsync(Guid id,Guid parentVersion,MediaReviewDecision decision,string? comment,CancellationToken ct=default) {
  if(!Enum.IsDefined(decision)||Text(comment).Length>4000)throw new BusinessRuleException("İnceleme geçersiz.");
  await using var tx=await db.BeginTransactionAsync(ct);var v=await db.MediaContentVersions.SingleOrDefaultAsync(v=>v.Id==id,ct)??throw new AccessDeniedException();
  var x=await permissions.RequireReviewerAsync(v.MediaRequestId,ct);ClubOperations.MatchVersion(x,parentVersion);
  if(await db.MediaContentVersions.AnyAsync(a=>a.MediaRequestId==x.Id&&a.Number>v.Number,ct))throw new BusinessRuleException("Yalnızca en yeni versiyon incelenebilir.");
  if(decision!=MediaReviewDecision.Comment&&v.ReviewStatus is not MediaReviewStatus.Pending and not MediaReviewStatus.AwaitingBoard)throw new BusinessRuleException("Versiyon inceleme beklemiyor.");
  if(decision==MediaReviewDecision.BoardApprove&&(!access.IsBoard||v.ReviewStatus!=MediaReviewStatus.AwaitingBoard))throw new AccessDeniedException();
  if(decision==MediaReviewDecision.Approve&&v.ReviewStatus!=MediaReviewStatus.Pending)throw new BusinessRuleException("Önce normal inceleme tamamlanmalıdır.");
  if(decision==MediaReviewDecision.RequestRevision) {
   if(string.IsNullOrWhiteSpace(comment))throw new BusinessRuleException("Revizyon açıklaması gereklidir.");
   v.ReviewStatus=MediaReviewStatus.RevisionRequested;x.ApprovedVersionId=null;Change(x,MediaStage.Revision,Text(comment));
  }
  if(decision is MediaReviewDecision.Approve or MediaReviewDecision.BoardApprove) {
   v.ReviewStatus=x.RequiresBoardApproval&&decision!=MediaReviewDecision.BoardApprove?MediaReviewStatus.AwaitingBoard:MediaReviewStatus.Approved;
   if(v.ReviewStatus==MediaReviewStatus.Approved){x.ApprovedVersionId=v.Id;Change(x,MediaStage.Approved,"V"+v.Number+" final tasarım onaylandı.");}
  }
  if(decision!=MediaReviewDecision.Comment){v.ReviewedById=access.UserId;v.ReviewedAt=clock.GetUtcNow();}
  db.MediaReviews.Add(new(){MediaContentVersionId=id,ReviewerId=access.UserId,Decision=decision,Comment=Text(comment)});
  x.UpdatedAt=clock.GetUtcNow();await NotifyAsync(x,"Tasarım incelemesi güncellendi: "+x.Title,"media-review:"+Guid.NewGuid(),ct);
  await SaveAsync(x,ct);await tx.CommitAsync(ct);await PushAsync(ct);
 }
 public async Task<Guid> SavePlanAsync(MediaPlanInput input,CancellationToken ct=default) {
  Validate(input);if(!Enum.IsDefined(input.Platform)||!Enum.IsDefined(input.Status)||input.PlannedAt==default)throw new BusinessRuleException("Paylaşım bilgileri geçersiz.");
  MediaRules.WebUrl(input.PublishedUrl);await using var tx=await db.BeginTransactionAsync(ct);
  var x=await permissions.RequireManagerAsync(input.MediaRequestId,ct);ClubOperations.MatchVersion(x,input.ParentVersion);
  var v=await db.MediaContentVersions.SingleOrDefaultAsync(v=>v.Id==input.MediaContentVersionId&&v.MediaRequestId==x.Id,ct)??throw new AccessDeniedException();
  var plan=input.Id==Guid.Empty?new MediaPublishingPlan{MediaRequestId=x.Id,OperationKey=input.OperationKey}:
   await db.MediaPublishingPlans.SingleOrDefaultAsync(p=>p.Id==input.Id&&p.MediaRequestId==x.Id,ct)??throw new AccessDeniedException();
  if(input.Id!=Guid.Empty) {ClubOperations.MatchVersion(plan,input.Version);if(plan.Status==PublishingStatus.Published)throw new BusinessRuleException("Yayımlanmış kayıt değiştirilemez.");}
  else {var existing=await db.MediaPublishingPlans.SingleOrDefaultAsync(p=>p.OperationKey==input.OperationKey,ct);if(existing!=null){if(existing.MediaRequestId!=x.Id)throw new AccessDeniedException();return existing.Id;}}
  plan.MediaContentVersionId=v.Id;
  if(!MediaRules.CanPublish(x,plan,v))throw new BusinessRuleException("Paylaşım planı güncel onaylı final versiyonunu kullanmalıdır.");
  await permissions.MemberAsync(input.ResponsibleId,x,ct);
  if(input.Status==PublishingStatus.Published&&(input.PublishedAt==null||string.IsNullOrWhiteSpace(input.PublishedUrl)))throw new BusinessRuleException("Gerçek paylaşım tarihi ve gönderi bağlantısı gereklidir.");
  if(input.PublishedAt.HasValue&&Utc(input.PublishedAt)>clock.GetUtcNow())throw new BusinessRuleException("Gerçek paylaşım tarihi gelecekte olamaz.");
  plan.Platform=input.Platform;plan.PlannedAt=ClubTime.ToUtc(input.PlannedAt);plan.Text=Text(input.Text);plan.Hashtags=Text(input.Hashtags);plan.ResponsibleId=input.ResponsibleId;plan.Status=input.Status;
  plan.PublishedAt=input.Status==PublishingStatus.Published?Utc(input.PublishedAt):null;plan.PublishedUrl=input.Status==PublishingStatus.Published?input.PublishedUrl:null;
  if(input.Id==Guid.Empty)db.MediaPublishingPlans.Add(plan);
  await db.SaveChangesAsync(ct);
  var plans=await db.MediaPublishingPlans.Where(p=>p.MediaRequestId==x.Id&&p.Status!=PublishingStatus.Cancelled).ToListAsync(ct);
  Change(x,plans.Count>0&&plans.All(p=>p.Status==PublishingStatus.Published)?MediaStage.Published:MediaStage.Scheduled,"Paylaşım planı güncellendi.");
  x.UpdatedAt=clock.GetUtcNow();await SaveAsync(x,ct);await tx.CommitAsync(ct);return plan.Id;
 }
 public async Task<Guid> AddAlbumAsync(MediaAlbumInput input,CancellationToken ct=default) {
  Validate(input);var scope=await sources.RequireAsync(new(EventId:input.EventId),true,ct);
  if(!await db.Terms.AnyAsync(t=>t.Id==scope.TermId&&!t.IsArchived,ct))throw new BusinessRuleException("Arşivlenmiş dönem değiştirilemez.");
  var x=new MediaAlbum{EventId=input.EventId,Title=Text(input.Title),Description=Text(input.Description)};db.MediaAlbums.Add(x);await db.SaveChangesAsync(ct);return x.Id;
 }
 public async Task<Guid> AddAlbumItemAsync(MediaAlbumItemInput input,CancellationToken ct=default) {
  Validate(input);if(!Enum.IsDefined(input.Kind)||!Enum.IsDefined(input.PublicationEligibility))throw new BusinessRuleException("Arşiv bilgileri geçersiz.");
  var album=await permissions.RequireAlbumAsync(input.AlbumId,true,ct);ClubOperations.MatchVersion(album,input.Version);
  var x=new MediaAlbumItem{AlbumId=album.Id,Title=Text(input.Title),Kind=input.Kind,CapturedAt=Utc(input.CapturedAt),UploadedById=access.UserId,PublicationEligibility=input.PublicationEligibility};
  db.MediaAlbumItems.Add(x);album.UpdatedAt=clock.GetUtcNow();await db.SaveChangesAsync(ct);return x.Id;
 }
}

