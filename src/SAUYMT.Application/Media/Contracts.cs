using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Media;
namespace SAUYMT.Application.Media;
public interface IMediaDbContext : IClubDbContext {
 DbSet<MediaRequest> MediaRequests {get;}
 DbSet<MediaRequestAssignment> MediaRequestAssignments {get;}
 DbSet<MediaContentVersion> MediaContentVersions {get;}
 DbSet<MediaReview> MediaReviews {get;}
 DbSet<MediaStatusHistory> MediaStatusHistories {get;}
 DbSet<MediaPublishingPlan> MediaPublishingPlans {get;}
 DbSet<MediaAlbum> MediaAlbums {get;}
 DbSet<MediaAlbumItem> MediaAlbumItems {get;}
}
