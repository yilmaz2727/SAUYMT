using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;

namespace SAUYMT.Domain.Tasks;

public enum WorkStatus
{
    [Display(Name = "Yapılacak")] Todo,
    [Display(Name = "Devam ediyor")] InProgress,
    [Display(Name = "İnceleniyor")] InReview,
    [Display(Name = "Engellenmiş")] Blocked,
    [Display(Name = "Tamamlandı")] Completed,
    [Display(Name = "İptal edildi")] Cancelled
}
public enum Priority
{
    [Display(Name = "Düşük")] Low,
    [Display(Name = "Normal")] Normal,
    [Display(Name = "Yüksek")] High,
    [Display(Name = "Kritik")] Critical
}

public sealed class WorkItem : Entity
{
    public Guid? CompetitionId { get; set; }
    public Competitions.Competition? Competition { get; set; }
    public Guid? CompetitionTeamId { get; set; }
    public Competitions.CompetitionTeam? CompetitionTeam { get; set; }
    public Guid? MediaRequestId { get; set; }
    public Media.MediaRequest? MediaRequest { get; set; }
    public Guid? SponsorshipRequestId { get; set; }
    public Sponsorship.SponsorshipRequest? SponsorshipRequest { get; set; }
    public Guid? SponsorshipOpportunityId { get; set; }
    public Sponsorship.SponsorshipOpportunity? SponsorshipOpportunity { get; set; }
    public Guid? OperationKey { get; set; }
    public Guid CommitteeId { get; set; }
    public Committee Committee { get; set; } = null!;
    public Guid TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;
    public Guid? EventId { get; set; }
    public ClubEvent? Event { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Priority Priority { get; set; } = Priority.Normal;
    public WorkStatus Status { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public bool IsArchived { get; set; }
    public List<WorkItemAssignment> Assignments { get; set; } = [];
    public bool IsOverdue(DateTimeOffset now) => DueAt < now && Status is not WorkStatus.Completed and not WorkStatus.Cancelled;
}

public sealed class WorkItemAssignment : Entity
{
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;
    public Guid UserId { get; set; }
    public MemberProfile User { get; set; } = null!;
}

public sealed class WorkStatusHistory : Entity
{
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;
    public WorkStatus Previous { get; set; }
    public WorkStatus Current { get; set; }
}
