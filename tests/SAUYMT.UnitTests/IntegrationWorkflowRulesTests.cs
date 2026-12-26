using SAUYMT.Application.Integration;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Media;
using Xunit;

namespace SAUYMT.UnitTests;

public sealed class IntegrationWorkflowRulesTests
{
    private static MediaRequest Approved(MediaContentType type=MediaContentType.Poster)
    {
        var version=new MediaContentVersion{ReviewStatus=MediaReviewStatus.Approved};
        return new(){ContentType=type,IsRequired=true,Stage=MediaStage.Approved,ApprovedVersionId=version.Id,Versions=[version]};
    }
    [Fact] public void EveryRequiredPosterMustHaveItsOwnApproval()
    {
        var first=Approved();var second=new MediaRequest{ContentType=MediaContentType.Poster,IsRequired=true};
        Assert.Equal(ChecklistStatus.Pending,Phase3WorkflowHooks.Expected([first,second],MediaChecklistKind.PosterApproved));
        second.IsRequired=false;Assert.Equal(ChecklistStatus.Completed,Phase3WorkflowHooks.Expected([first,second],MediaChecklistKind.PosterApproved));
    }
    [Fact] public void NewRevisionCannotInheritAnOldApproval()
    {
        var request=Approved();request.ApprovedVersionId=null;request.Stage=MediaStage.Designing;
        Assert.False(Phase3WorkflowHooks.HasApproval(request));
        Assert.Equal(ChecklistStatus.Pending,Phase3WorkflowHooks.Expected([request],MediaChecklistKind.PosterApproved));
    }
    [Fact] public void DesignApprovalIsSeparateFromActualPublication()
    {
        var request=Approved(MediaContentType.Announcement);
        Assert.True(Phase3WorkflowHooks.HasApproval(request));Assert.False(Phase3WorkflowHooks.HasPublication(request));
        Assert.Equal(ChecklistStatus.Pending,Phase3WorkflowHooks.Expected([request],MediaChecklistKind.AnnouncementPublished));
    }
    [Fact] public void EveryActivePlatformNeedsCurrentVersionAndPublicationProof()
    {
        var request=Approved(MediaContentType.InstagramPost);
        request.PublishingPlans.Add(new(){MediaContentVersionId=request.ApprovedVersionId!.Value,Status=PublishingStatus.Published,PublishedAt=DateTimeOffset.UtcNow,PublishedUrl="https://example.test/one"});
        Assert.True(Phase3WorkflowHooks.HasPublication(request));
        var pending=new MediaPublishingPlan{MediaContentVersionId=request.ApprovedVersionId.Value,Status=PublishingStatus.Scheduled};request.PublishingPlans.Add(pending);
        Assert.False(Phase3WorkflowHooks.HasPublication(request));pending.Status=PublishingStatus.Cancelled;Assert.True(Phase3WorkflowHooks.HasPublication(request));
        request.PublishingPlans[0].MediaContentVersionId=Guid.NewGuid();Assert.False(Phase3WorkflowHooks.HasPublication(request));
    }
    [Fact] public void OptionalCancelledAndArchivedRequestsDoNotBlockRequiredCoverage()
    {
        var required=Approved(MediaContentType.Certificate);var optional=new MediaRequest{ContentType=MediaContentType.Certificate,IsRequired=false};
        var cancelled=new MediaRequest{ContentType=MediaContentType.Certificate,IsRequired=true,Stage=MediaStage.Cancelled};
        var archived=new MediaRequest{ContentType=MediaContentType.Certificate,IsRequired=true,IsArchived=true};
        Assert.Equal(ChecklistStatus.Completed,Phase3WorkflowHooks.Expected([required,optional,cancelled,archived],MediaChecklistKind.CertificatesApproved));
        Assert.Equal(ChecklistStatus.NotApplicable,Phase3WorkflowHooks.Expected([optional,cancelled,archived],MediaChecklistKind.CertificatesApproved));
    }
    [Theory]
    [InlineData(MediaContentType.Poster,false)]
    [InlineData(MediaContentType.Certificate,false)]
    [InlineData(MediaContentType.InstagramPost,true)]
    [InlineData(MediaContentType.SponsorPromotion,true)]
    public void ObligationSemanticsDistinguishDesignAndPublishing(MediaContentType content,bool requiresPublication)=>Assert.Equal(requiresPublication,Phase3WorkflowHooks.RequiresPublication(content));
}
