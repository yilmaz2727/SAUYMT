using SAUYMT.Domain.Common;
namespace SAUYMT.Domain.Media;
public static class MediaRules
{
 public static bool CanTransition(MediaStage from,MediaStage to)=>from==to || (from,to) switch {
  (MediaStage.New,MediaStage.Reviewing)=>true,
  (MediaStage.Reviewing,MediaStage.Assigned)=>true,
  (MediaStage.Assigned,MediaStage.Designing)=>true,
  (MediaStage.Designing,MediaStage.PendingReview)=>true,
  (MediaStage.PendingReview,MediaStage.Revision or MediaStage.Approved)=>true,
  (MediaStage.Revision,MediaStage.Designing)=>true,
  (MediaStage.Approved,MediaStage.Scheduled)=>true,
  (MediaStage.Scheduled,MediaStage.Published)=>true,
  (_,MediaStage.Cancelled) when from!=MediaStage.Published=>true,
  _=>false };
 public static void RequireTransition(MediaStage from,MediaStage to) {
  if(!Enum.IsDefined(from)||!Enum.IsDefined(to)||!CanTransition(from,to)) throw new BusinessRuleException("Bu medya durum geçişine izin verilmiyor.");
 }
 public static bool CanPublish(MediaRequest request,MediaPublishingPlan plan,MediaContentVersion version)=>
  !request.IsArchived && request.Stage!=MediaStage.Cancelled && request.ApprovedVersionId==version.Id &&
  plan.MediaRequestId==request.Id && plan.MediaContentVersionId==version.Id && version.MediaRequestId==request.Id &&
  version.ReviewStatus==MediaReviewStatus.Approved;
 public static void WebUrl(string? value) {
  if(!string.IsNullOrWhiteSpace(value)&&(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme is not "http" and not "https"))
   throw new BusinessRuleException("Yalnızca HTTP/HTTPS bağlantıları kullanılabilir.");
 }
}
