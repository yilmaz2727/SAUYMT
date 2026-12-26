using SAUYMT.Domain.Media;
using SAUYMT.Domain.Common;
namespace SAUYMT.UnitTests;
public sealed class MediaRulesTests {
 [Theory]
 [InlineData(MediaStage.New,MediaStage.Reviewing)]
 [InlineData(MediaStage.Reviewing,MediaStage.Assigned)]
 [InlineData(MediaStage.Assigned,MediaStage.Designing)]
 [InlineData(MediaStage.Designing,MediaStage.PendingReview)]
 [InlineData(MediaStage.PendingReview,MediaStage.Revision)]
 [InlineData(MediaStage.Revision,MediaStage.Designing)]
 [InlineData(MediaStage.PendingReview,MediaStage.Approved)]
 [InlineData(MediaStage.Approved,MediaStage.Scheduled)]
 [InlineData(MediaStage.Scheduled,MediaStage.Published)]
 public void Lifecycle_has_explicit_valid_edges(MediaStage from,MediaStage to)=>Assert.True(MediaRules.CanTransition(from,to));
 [Theory]
 [InlineData(MediaStage.New,MediaStage.Published)]
 [InlineData(MediaStage.Designing,MediaStage.Approved)]
 [InlineData(MediaStage.Published,MediaStage.Cancelled)]
 [InlineData(MediaStage.Cancelled,MediaStage.Designing)]
 public void Invalid_edges_are_rejected(MediaStage from,MediaStage to)=>Assert.Throws<BusinessRuleException>(()=>MediaRules.RequireTransition(from,to));
 [Fact]public void Publishing_binds_the_exact_final_version_and_actual_parent() {
  var request=new MediaRequest();var version=new MediaContentVersion{MediaRequestId=request.Id,ReviewStatus=MediaReviewStatus.Approved};
  var plan=new MediaPublishingPlan{MediaRequestId=request.Id,MediaContentVersionId=version.Id};request.ApprovedVersionId=version.Id;
  Assert.True(MediaRules.CanPublish(request,plan,version));request.ApprovedVersionId=Guid.NewGuid();Assert.False(MediaRules.CanPublish(request,plan,version));
  request.ApprovedVersionId=version.Id;version.MediaRequestId=Guid.NewGuid();Assert.False(MediaRules.CanPublish(request,plan,version));
 }
 [Theory]
 [InlineData("javascript:alert(1)")]
 [InlineData("file:///c:/secret")]
 [InlineData("//example.test")]
 public void Published_links_reject_active_or_local_schemes(string url)=>Assert.Throws<BusinessRuleException>(()=>MediaRules.WebUrl(url));
 [Fact]public void Https_publication_link_is_accepted()=>MediaRules.WebUrl("https://example.test/post/123");
}

