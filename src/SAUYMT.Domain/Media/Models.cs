using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Events;
namespace SAUYMT.Domain.Media;
public enum MediaStage { [Display(Name="Yeni talep")] New, [Display(Name="İnceleniyor")] Reviewing, [Display(Name="Sorumlu atandı")] Assigned, [Display(Name="Tasarlanıyor")] Designing, [Display(Name="İnceleme bekliyor")] PendingReview, [Display(Name="Revizyon gerekli")] Revision, [Display(Name="Onaylandı")] Approved, [Display(Name="Paylaşım planlandı")] Scheduled, [Display(Name="Paylaşıldı")] Published, [Display(Name="İptal edildi")] Cancelled }
public enum MediaContentType { [Display(Name="Etkinlik afişi")] Poster, [Display(Name="Instagram gönderisi")] InstagramPost, [Display(Name="Instagram hikâyesi")] InstagramStory, [Display(Name="LinkedIn gönderisi")] LinkedInPost, [Display(Name="Video / Reels")] Video, [Display(Name="Sertifika")] Certificate, [Display(Name="Duyuru")] Announcement, [Display(Name="Sunum")] Presentation, [Display(Name="Sponsor tanıtımı")] SponsorPromotion, [Display(Name="Etkinlik sonrası paylaşım")] AfterEvent, [Display(Name="Fotoğraf / video düzenleme")] Editing, [Display(Name="Diğer")] Other }
public enum MediaReviewStatus { [Display(Name="Taslak")] Draft, [Display(Name="İnceleme bekliyor")] Pending, [Display(Name="Revizyon istendi")] RevisionRequested, [Display(Name="Onaylandı")] Approved, [Display(Name="Yönetim onayı bekliyor")] AwaitingBoard }
public enum MediaReviewDecision { [Display(Name="Yorum")] Comment, [Display(Name="Revizyon iste")] RequestRevision, [Display(Name="Onayla")] Approve, [Display(Name="Yönetim onayı")] BoardApprove }
public enum PublishingPlatform { Instagram, LinkedIn, X, YouTube, [Display(Name="Kulüp web sitesi")] Website, [Display(Name="WhatsApp duyuru grubu")] WhatsApp, [Display(Name="Diğer")] Other }
public enum PublishingStatus { [Display(Name="Taslak")] Draft, [Display(Name="Planlandı")] Scheduled, [Display(Name="Paylaşılmayı bekliyor")] AwaitingPublication, [Display(Name="Paylaşıldı")] Published, [Display(Name="Ertelendi")] Postponed, [Display(Name="İptal edildi")] Cancelled }
public enum PublicationEligibility { [Display(Name="Özel / yayın izni yok")] Private, [Display(Name="İzin incelemesi gerekiyor")] NeedsReview, [Display(Name="Yayın izni doğrulandı")] VerifiedConsent }
public enum AlbumMediaKind { [Display(Name="Fotoğraf")] Photo, [Display(Name="Video")] Video }
public sealed class MediaRequest : Entity
{
 public Guid CommitteeId {get;set;} public Committee Committee {get;set;}=null!;
 public Guid SourceCommitteeId {get;set;} public Committee SourceCommittee {get;set;}=null!;
 public Guid TermId {get;set;} public AcademicTerm Term {get;set;}=null!;
 public Guid RequestedById {get;set;} public MemberProfile RequestedBy {get;set;}=null!;
 public Guid? EventId {get;set;} public ClubEvent? Event {get;set;}
 public Guid? CompetitionId {get;set;} public Guid? CompetitionTeamId {get;set;}
 public Guid? SponsorshipAgreementId {get;set;} public Guid? SponsorObligationId {get;set;} public Guid? AnnouncementId {get;set;}
 public string Title {get;set;}=""; public string Description {get;set;}="";
 public MediaContentType ContentType {get;set;} public string Format {get;set;}="";
 public string RequiredInformation {get;set;}=""; public string References {get;set;}="";
 public string LogoRequirements {get;set;}=""; public string Audience {get;set;}="";
 public int Priority {get;set;}=2; public DateTimeOffset? DueAt {get;set;}
 public DateTimeOffset? ReviewDueAt {get;set;} public DateTimeOffset? DesiredPublishAt {get;set;}
 public MediaStage Stage {get;set;} public bool IsRequired {get;set;}=true;
 public bool RequiresBoardApproval {get;set;} public bool IsArchived {get;set;}
 public Guid OperationKey {get;set;}=Guid.NewGuid(); public Guid? ApprovedVersionId {get;set;}
 public List<MediaRequestAssignment> Assignments {get;set;}=[];
 public List<MediaContentVersion> Versions {get;set;}=[];
 public List<MediaPublishingPlan> PublishingPlans {get;set;}=[];
}
public sealed class MediaRequestAssignment : Entity {
 public Guid MediaRequestId {get;set;} public MediaRequest MediaRequest {get;set;}=null!;
 public Guid UserId {get;set;} public MemberProfile User {get;set;}=null!;
}
public sealed class MediaContentVersion : Entity {
 public Guid MediaRequestId {get;set;} public MediaRequest MediaRequest {get;set;}=null!;
 public int Number {get;set;} public Guid UploadedById {get;set;} public MemberProfile UploadedBy {get;set;}=null!;
 public string Description {get;set;}=""; public string RevisionNotes {get;set;}="";
 public MediaReviewStatus ReviewStatus {get;set;} public Guid? ReviewedById {get;set;}
 public MemberProfile? ReviewedBy {get;set;} public DateTimeOffset? ReviewedAt {get;set;}
 public List<MediaReview> Reviews {get;set;}=[];
}
public sealed class MediaReview : Entity {
 public Guid MediaContentVersionId {get;set;} public MediaContentVersion MediaContentVersion {get;set;}=null!;
 public Guid ReviewerId {get;set;} public MemberProfile Reviewer {get;set;}=null!;
 public MediaReviewDecision Decision {get;set;} public string Comment {get;set;}="";
}
public sealed class MediaStatusHistory : Entity {
 public Guid MediaRequestId {get;set;} public MediaRequest MediaRequest {get;set;}=null!;
 public MediaStage From {get;set;} public MediaStage To {get;set;}
 public Guid ActorId {get;set;} public MemberProfile Actor {get;set;}=null!; public string Reason {get;set;}="";
}
public sealed class MediaPublishingPlan : Entity {
 public Guid MediaRequestId {get;set;} public MediaRequest MediaRequest {get;set;}=null!;
 public Guid MediaContentVersionId {get;set;} public MediaContentVersion MediaContentVersion {get;set;}=null!;
 public PublishingPlatform Platform {get;set;} public DateTimeOffset PlannedAt {get;set;}
 public string Text {get;set;}=""; public string Hashtags {get;set;}="";
 public Guid ResponsibleId {get;set;} public MemberProfile Responsible {get;set;}=null!;
 public PublishingStatus Status {get;set;} public DateTimeOffset? PublishedAt {get;set;}
 public string? PublishedUrl {get;set;} public Guid OperationKey {get;set;}=Guid.NewGuid();
}
public sealed class MediaAlbum : Entity {
 public Guid EventId {get;set;} public ClubEvent Event {get;set;}=null!;
 public string Title {get;set;}=""; public string Description {get;set;}=""; public bool IsArchived {get;set;}
 public List<MediaAlbumItem> Items {get;set;}=[];
}
public sealed class MediaAlbumItem : Entity {
 public Guid AlbumId {get;set;} public MediaAlbum Album {get;set;}=null!;
 public string Title {get;set;}=""; public AlbumMediaKind Kind {get;set;}
 public DateTimeOffset? CapturedAt {get;set;} public Guid UploadedById {get;set;}
 public MemberProfile UploadedBy {get;set;}=null!; public PublicationEligibility PublicationEligibility {get;set;}
}


