using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Media;
namespace SAUYMT.Application.Media;
public sealed class MediaRequestInput {
 public Guid Id {get;set;} public Guid Version {get;set;} public Guid OperationKey {get;set;}=Guid.NewGuid();
 public Guid? EventId {get;set;} public Guid? CompetitionId {get;set;} public Guid? CompetitionTeamId {get;set;}
 public Guid? SponsorshipAgreementId {get;set;} public Guid? SponsorObligationId {get;set;} public Guid? AnnouncementId {get;set;}
 public Guid? SourceCommitteeId {get;set;} public Guid? TermId {get;set;}
 [Required,StringLength(180),Display(Name="Talep başlığı")] public string Title {get;set;}="";
 [StringLength(4000),Display(Name="Açıklama")] public string Description {get;set;}="";
 [Display(Name="İçerik türü")] public MediaContentType ContentType {get;set;}
 [StringLength(500),Display(Name="Boyutlar ve format")] public string Format {get;set;}="";
 [StringLength(4000),Display(Name="Gerekli bilgiler")] public string RequiredInformation {get;set;}="";
 [StringLength(4000),Display(Name="Referanslar")] public string References {get;set;}="";
 [StringLength(4000),Display(Name="Sponsor logosu gereksinimleri")] public string LogoRequirements {get;set;}="";
 [StringLength(500),Display(Name="Hedef kitle")] public string Audience {get;set;}="";
 [Range(1,5),Display(Name="Öncelik (1 en yüksek)")] public int Priority {get;set;}=2;
 [Display(Name="Teslim tarihi")] public DateTime? DueAt {get;set;}
 [Display(Name="İnceleme tarihi")] public DateTime? ReviewDueAt {get;set;}
 [Display(Name="Planlanan paylaşım")] public DateTime? DesiredPublishAt {get;set;}
 [Display(Name="Zorunlu talep")] public bool IsRequired {get;set;}=true;
 [Display(Name="Ek yönetim onayı gerekli")] public bool RequiresBoardApproval {get;set;}
}
public sealed class MediaVersionInput {
 public Guid MediaRequestId {get;set;} public Guid Version {get;set;}
 [Required,StringLength(4000),Display(Name="Tasarım açıklaması")] public string Description {get;set;}="";
 [StringLength(4000),Display(Name="Revizyon notları")] public string RevisionNotes {get;set;}="";
}
public sealed class MediaPlanInput {
 public Guid Id {get;set;} public Guid Version {get;set;} public Guid MediaRequestId {get;set;}
 public Guid MediaContentVersionId {get;set;} public Guid ParentVersion {get;set;}
 public Guid OperationKey {get;set;}=Guid.NewGuid();
 [Display(Name="Platform")] public PublishingPlatform Platform {get;set;}
 [Display(Name="Planlanan tarih")] public DateTime PlannedAt {get;set;}
 [StringLength(4000),Display(Name="Paylaşım metni")] public string Text {get;set;}="";
 [StringLength(1000),Display(Name="Hashtag'ler")] public string Hashtags {get;set;}="";
 [Display(Name="Sorumlu")] public Guid ResponsibleId {get;set;}
 [Display(Name="Durum")] public PublishingStatus Status {get;set;}=PublishingStatus.Scheduled;
 [Display(Name="Gerçek paylaşım tarihi")] public DateTime? PublishedAt {get;set;}
 [Url,StringLength(1000),Display(Name="Yayımlanan gönderi bağlantısı")] public string? PublishedUrl {get;set;}
}
public sealed class MediaAlbumInput {
 public Guid EventId {get;set;} [Required,StringLength(180),Display(Name="Albüm adı")] public string Title {get;set;}="";
 [StringLength(4000),Display(Name="Açıklama")] public string Description {get;set;}="";
}
public sealed class MediaAlbumItemInput {
 public Guid AlbumId {get;set;} public Guid Version {get;set;}
 [Required,StringLength(180),Display(Name="Dosya başlığı")] public string Title {get;set;}="";
 [Display(Name="Tür")] public AlbumMediaKind Kind {get;set;}
 [Display(Name="Çekim tarihi")] public DateTime? CapturedAt {get;set;}
 [Display(Name="Yayın izni")] public PublicationEligibility PublicationEligibility {get;set;}
}
public sealed class MediaFilter {
 public Guid? TermId {get;set;} public Guid? ResponsibleId {get;set;} public MediaStage? Stage {get;set;}
 public MediaContentType? ContentType {get;set;} public string? Q {get;set;} public DateTime? From {get;set;}
 public DateTime? To {get;set;} public bool Archived {get;set;}
}
