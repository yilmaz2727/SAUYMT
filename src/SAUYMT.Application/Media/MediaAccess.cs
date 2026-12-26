using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Integration;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Media;
using SAUYMT.Application.Competitions;
namespace SAUYMT.Application.Media;
public sealed class MediaAccess(IMediaDbContext db,IClubAccess access,IPhase3SourceAccess sources)
{
 public IQueryable<MediaRequest> Requests() {
  var captainTeams=((ICompetitionDbContext)db).CompetitionTeams.Where(x=>x.CaptainId==access.UserId).Select(x=>x.Id);
  return db.MediaRequests.Where(x=>db.Members.Any(u=>u.Id==access.UserId&&u.IsActive)&&
   (access.IsBoard||x.RequestedById==access.UserId||x.CompetitionTeamId!=null&&captainTeams.Contains(x.CompetitionTeamId.Value)||x.Assignments.Any(a=>a.UserId==access.UserId)&&db.Memberships.Any(m=>m.UserId==access.UserId&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId)||
    db.Memberships.Any(m=>m.UserId==access.UserId&&m.TermId==x.TermId&&m.IsLeader&&(m.CommitteeId==x.CommitteeId||m.CommitteeId==x.SourceCommitteeId))));
 }
 public static Phase3Source Source(MediaRequest x)=>new(x.EventId,x.CompetitionId,x.CompetitionTeamId,x.SponsorshipAgreementId,x.SponsorObligationId,x.AnnouncementId,
  x.EventId==null&&x.CompetitionId==null&&x.CompetitionTeamId==null&&x.SponsorshipAgreementId==null&&x.SponsorObligationId==null&&x.AnnouncementId==null?x.SourceCommitteeId:null,
  x.EventId==null&&x.CompetitionId==null&&x.CompetitionTeamId==null&&x.SponsorshipAgreementId==null&&x.SponsorObligationId==null&&x.AnnouncementId==null?x.TermId:null);
 public async Task OpenAsync(MediaRequest x,CancellationToken ct=default) {
  if(x.IsArchived||x.Stage==MediaStage.Cancelled||!await db.Terms.AnyAsync(t=>t.Id==x.TermId&&!t.IsArchived,ct)||!await db.Committees.AnyAsync(c=>c.Id==x.CommitteeId&&c.IsActive&&c.IsMedia,ct))
   throw new BusinessRuleException("Talep, medya komitesi ve dönem düzenlemeye açık olmalıdır.");
  await sources.RequireOpenAsync(Source(x),ct);
 }
 public async Task<bool> CanManageAsync(MediaRequest x,CancellationToken ct=default)=>access.IsBoard||
  await db.Memberships.AnyAsync(m=>m.UserId==access.UserId&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId&&m.IsLeader&&m.User.IsActive,ct);
 public async Task<bool> CanDesignAsync(MediaRequest x,CancellationToken ct=default)=>await CanManageAsync(x,ct)||
  x.Assignments.Any(a=>a.UserId==access.UserId)&&await db.Memberships.AnyAsync(m=>m.UserId==access.UserId&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId&&m.User.IsActive,ct);
 public async Task<MediaRequest> RequireRequestAsync(Guid id,bool manage,CancellationToken ct=default) {
  var x=await Requests().Include(x=>x.Assignments).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
  if(manage) {
   await OpenAsync(x,ct);
   if(!await CanDesignAsync(x,ct))throw new AccessDeniedException();
  } else if(!await CanDesignAsync(x,ct))
   await sources.RequireAsync(Source(x),false,ct);
  return x;
 }
 public async Task<MediaRequest> RequireManagerAsync(Guid id,CancellationToken ct=default) {
  var x=await RequireRequestAsync(id,true,ct);if(!await CanManageAsync(x,ct))throw new AccessDeniedException();return x;
 }
 public async Task<MediaRequest> RequireReviewerAsync(Guid id,CancellationToken ct=default) {
  var x=await RequireRequestAsync(id,false,ct);await OpenAsync(x,ct);
  if(!await CanManageAsync(x,ct)) {
   await sources.RequireAsync(Source(x),true,ct);
   if(x.RequestedById!=access.UserId&&!await access.CanAccessAsync(x.SourceCommitteeId,x.TermId,true,ct)) {
    // Actual team ownership is checked by CompetitionAccess, including active captain, open term and source scope.
    if(x.CompetitionTeamId is not {} teamId)throw new AccessDeniedException();
    await sources.RequireAsync(new Phase3Source(CompetitionTeamId:teamId),true,ct);
   }
  }
  return x;
 }
 public async Task<MediaContentVersion> RequireVersionUploadAsync(Guid id,CancellationToken ct=default) {
  var x=await db.MediaContentVersions.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
  var parent=await RequireRequestAsync(x.MediaRequestId,true,ct);
  if(x.ReviewStatus!=MediaReviewStatus.Draft||await db.MediaContentVersions.AnyAsync(v=>v.MediaRequestId==parent.Id&&v.Number>x.Number,ct))
   throw new BusinessRuleException("İncelemeye gönderilen veya eski versiyon değiştirilemez; yeni revizyon oluşturun.");
  return x;
 }
 public async Task<MediaContentVersion> RequireVersionAsync(Guid id,bool write=false,CancellationToken ct=default) {
  var x=await db.MediaContentVersions.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
  await RequireRequestAsync(x.MediaRequestId,write,ct);return x;
 }
 public async Task<SAUYMT.Domain.Events.ClubEvent> RequireAlbumCreationAsync(Guid eventId,CancellationToken ct=default) {
  var e=await db.Events.Include(x=>x.Term).Include(x=>x.Committee).SingleOrDefaultAsync(x=>x.Id==eventId,ct)??throw new AccessDeniedException();
  if(!await db.Members.AnyAsync(m=>m.Id==access.UserId&&m.IsActive,ct))throw new AccessDeniedException();
  var mediaLeader=await db.Memberships.AnyAsync(m=>m.UserId==access.UserId&&m.TermId==e.TermId&&m.IsLeader&&m.Committee.IsMedia&&m.Committee.IsActive,ct);
  if(!access.IsBoard&&!mediaLeader&&!await access.CanAccessAsync(e.CommitteeId,e.TermId,true,ct))throw new AccessDeniedException();
  if(e.IsArchived||e.Term.IsArchived||!e.Committee.IsActive)throw new BusinessRuleException("Etkinlik ve dönem arşivlenmemiş, kaynak komite aktif olmalıdır.");
  return e;
 }
 public async Task<MediaAlbum> RequireAlbumAsync(Guid id,bool manage,CancellationToken ct=default) {
  var x=await db.MediaAlbums.Include(a=>a.Event).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();
  if(!await db.Members.AnyAsync(m=>m.Id==access.UserId&&m.IsActive,ct))throw new AccessDeniedException();
  var media=await db.Memberships.AnyAsync(m=>m.UserId==access.UserId&&m.TermId==x.Event.TermId&&m.Committee.IsMedia&&(!manage||m.IsLeader),ct);
  if(!access.IsBoard&&!media&&!await access.CanAccessAsync(x.Event.CommitteeId,x.Event.TermId,manage,ct))throw new AccessDeniedException();
  if(manage&&(x.IsArchived||x.Event.IsArchived||!await db.Committees.AnyAsync(c=>c.Id==x.Event.CommitteeId&&c.IsActive,ct)||!await db.Committees.AnyAsync(c=>c.IsMedia&&c.IsActive,ct)||!await db.Terms.AnyAsync(t=>t.Id==x.Event.TermId&&!t.IsArchived,ct)))
   throw new BusinessRuleException("Arşivlenmiş albüm veya dönem değiştirilemez.");
  return x;
 }
 public async Task<MediaAlbumItem> RequireAlbumItemAsync(Guid id,bool manage,CancellationToken ct=default) {
  var x=await db.MediaAlbumItems.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new AccessDeniedException();await RequireAlbumAsync(x.AlbumId,manage,ct);return x;
 }
 public async Task MemberAsync(Guid user,MediaRequest x,CancellationToken ct=default) {
  if(!await db.Memberships.AnyAsync(m=>m.UserId==user&&m.User.IsActive&&m.CommitteeId==x.CommitteeId&&m.TermId==x.TermId,ct))
   throw new BusinessRuleException("Sorumlu bu dönemde medya komitesinin aktif üyesi olmalıdır.");
 }
}



