using Microsoft.EntityFrameworkCore;
using SAUYMT.Domain.Media;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Sponsorship;
namespace SAUYMT.Infrastructure.Persistence;
internal static class MediaMapping {
 public static void Configure(ModelBuilder b) {
  b.Entity<MediaRequest>().HasOne(x=>x.Committee).WithMany().HasForeignKey(x=>x.CommitteeId);
  b.Entity<MediaRequest>().HasOne(x=>x.SourceCommittee).WithMany().HasForeignKey(x=>x.SourceCommitteeId);
  b.Entity<MediaRequest>().HasOne(x=>x.RequestedBy).WithMany().HasForeignKey(x=>x.RequestedById);
  b.Entity<MediaRequest>().HasOne(x=>x.Event).WithMany().HasForeignKey(x=>new{x.EventId,x.SourceCommitteeId,x.TermId}).HasPrincipalKey(x=>new{x.Id,x.CommitteeId,x.TermId});
  b.Entity<MediaRequest>().HasOne<SponsorshipAgreement>().WithMany().HasForeignKey(x=>x.SponsorshipAgreementId);
  b.Entity<MediaRequest>().HasOne<SponsorObligation>().WithMany().HasForeignKey(x=>x.SponsorObligationId);
  b.Entity<MediaRequest>().HasOne<Announcement>().WithMany().HasForeignKey(x=>x.AnnouncementId);
  b.Entity<MediaRequest>().HasIndex(x=>x.OperationKey).IsUnique();
  b.Entity<MediaRequest>().HasIndex(x=>new{x.TermId,x.CommitteeId,x.Stage,x.DueAt});
  b.Entity<MediaRequest>().HasOne<MediaContentVersion>().WithMany().HasForeignKey(x=>x.ApprovedVersionId);
  b.Entity<MediaRequest>().ToTable(t=>t.HasCheckConstraint("CK_MediaRequest_OneSource","num_nonnulls(\"EventId\",\"CompetitionId\",\"CompetitionTeamId\",\"SponsorshipAgreementId\",\"SponsorObligationId\",\"AnnouncementId\") <= 1"));
  b.Entity<MediaRequestAssignment>().HasIndex(x=>new{x.MediaRequestId,x.UserId}).IsUnique();
  b.Entity<MediaContentVersion>().HasIndex(x=>new{x.MediaRequestId,x.Number}).IsUnique();
  b.Entity<MediaContentVersion>().HasOne(x=>x.UploadedBy).WithMany().HasForeignKey(x=>x.UploadedById);
  b.Entity<MediaContentVersion>().HasOne(x=>x.ReviewedBy).WithMany().HasForeignKey(x=>x.ReviewedById);
  b.Entity<MediaContentVersion>().ToTable(t=>t.HasCheckConstraint("CK_MediaVersion_Number","\"Number\" > 0"));
  b.Entity<MediaPublishingPlan>().HasIndex(x=>x.OperationKey).IsUnique();
  b.Entity<MediaPublishingPlan>().HasIndex(x=>new{x.Status,x.PlannedAt});
  b.Entity<MediaAlbum>().HasIndex(x=>x.EventId);
  foreach(var type in new[]{typeof(MediaRequest),typeof(MediaContentVersion),typeof(MediaReview),typeof(MediaStatusHistory),typeof(MediaPublishingPlan),typeof(MediaAlbum),typeof(MediaAlbumItem)})
   foreach(var p in b.Entity(type).Metadata.GetProperties().Where(x=>x.ClrType==typeof(string)))p.SetMaxLength(p.Name=="Title"?180:p.Name=="PublishedUrl"?1000:4000);
 }
}
