using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Domain.Operations;

public sealed class Notification : Entity
{
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Link { get; set; } = "/";
    public string DeduplicationKey { get; set; } = "";
    public bool IsRead { get; set; }
}

public sealed class Announcement : Entity
{
    public Guid TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public Guid? ActorId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Action { get; set; } = "";
}

// Typed links preserve referential integrity; additional module FKs arrive with those modules.
public sealed class Document : Entity
{
    public Guid? CompetitionId { get; set; }
    public Competitions.Competition? Competition { get; set; }
    public Guid? CompetitionTeamId { get; set; }
    public Competitions.CompetitionTeam? CompetitionTeam { get; set; }
    public Guid? MediaRequestId { get; set; }
    public Media.MediaRequest? MediaRequest { get; set; }
    public Guid? MediaContentVersionId { get; set; }
    public Media.MediaContentVersion? MediaContentVersion { get; set; }
    public Guid? MediaAlbumItemId { get; set; }
    public Media.MediaAlbumItem? MediaAlbumItem { get; set; }
    public Guid? WorkItemId { get; set; }
    public WorkItem? WorkItem { get; set; }
    public Guid? CompanyId { get; set; }
    public Sponsorship.Company? Company { get; set; }
    public Guid? SponsorshipRequestId { get; set; }
    public Sponsorship.SponsorshipRequest? SponsorshipRequest { get; set; }
    public Guid? SponsorshipOpportunityId { get; set; }
    public Sponsorship.SponsorshipOpportunity? SponsorshipOpportunity { get; set; }
    public Guid? SponsorshipAgreementId { get; set; }
    public Sponsorship.SponsorshipAgreement? SponsorshipAgreement { get; set; }
    public Guid? SponsorshipInteractionId { get; set; }
    public Sponsorship.SponsorshipInteraction? SponsorshipInteraction { get; set; }
    public Guid? SponsorshipDeliveryId { get; set; }
    public Sponsorship.SponsorshipDelivery? SponsorshipDelivery { get; set; }
    public Guid? SponsorObligationId { get; set; }
    public Sponsorship.SponsorObligation? SponsorObligation { get; set; }
    public string OriginalName { get; set; } = "";
    public string StorageKey { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }
}
