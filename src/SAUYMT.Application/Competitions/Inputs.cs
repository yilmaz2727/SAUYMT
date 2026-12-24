using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Competitions;
using SAUYMT.Domain.Events;
namespace SAUYMT.Application.Competitions;
public sealed class CompetitionInput
{
    public Guid? Id { get; set; } public Guid Version { get; set; }
    public Guid CommitteeId { get; set; } public Guid TermId { get; set; } public Guid CategoryId { get; set; }
    [Required(ErrorMessage="Yarışma adı gerekli."),StringLength(180)] public string Title { get; set; }="";
    [Required,StringLength(180)] public string Organizer { get; set; }="";
    [StringLength(4000)] public string Description { get; set; }="";
    [Url,StringLength(500)] public string? OfficialUrl { get; set; } [Url,StringLength(500)] public string? ApplicationUrl { get; set; } [Url,StringLength(500)] public string? SpecificationUrl { get; set; }
    public DateTime? ApplicationOpensAt { get; set; } public DateTime? ApplicationDeadline { get; set; } public DateTime? StartsAt { get; set; } public DateTime? EndsAt { get; set; } public DateTime? ResultAt { get; set; }
    [StringLength(180)] public string Country { get; set; }=""; [StringLength(180)] public string City { get; set; }=""; public CompetitionMode Mode { get; set; }
    [Range(1,100)] public int MinimumTeamSize { get; set; }=1; [Range(1,100)] public int MaximumTeamSize { get; set; }=5; public bool AllowMultipleTeamsPerMember { get; set; }
    [StringLength(4000)] public string ParticipationConditions { get; set; }=""; [Range(0,999999999)] public decimal ApplicationFee { get; set; } public string Currency { get; set; }="TRY";
    [StringLength(4000)] public string Rewards { get; set; }=""; [StringLength(4000)] public string RequiredSkills { get; set; }=""; [StringLength(4000)] public string SuggestedTechnologies { get; set; }="";
    public Guid ResearchOwnerId { get; set; } [StringLength(4000)] public string ResearchNotes { get; set; }=""; public DateTime? LastVerifiedAt { get; set; }
}
public sealed class CompetitionEvaluationInput
{
    public Guid CompetitionId { get; set; } public Guid Version { get; set; } public CompetitionStatus Decision { get; set; }=CompetitionStatus.Researching;
    [Range(1,5)] public int ExpertiseFit { get; set; }=3; [Range(1,5)] public int TeamFeasibility { get; set; }=3; [Range(1,5)] public int PreparationTime { get; set; }=3; [Range(1,5)] public int CostScore { get; set; }=3; [Range(1,5)] public int TechnicalFit { get; set; }=3; [Range(1,5)] public int AcademicValue { get; set; }=3; [Range(1,5)] public int CareerValue { get; set; }=3; [Range(1,5)] public int AwardPotential { get; set; }=3;
    [StringLength(4000)] public string Notes { get; set; }="";
}
public sealed class CompetitionTeamInput
{
    public Guid? Id { get; set; } public Guid Version { get; set; } public Guid CompetitionId { get; set; }
    [Required,StringLength(180)] public string Name { get; set; }=""; public Guid CaptainId { get; set; }
    [StringLength(180)] public string Mentor { get; set; }=""; [StringLength(180)] public string ProjectName { get; set; }=""; [StringLength(4000)] public string ProjectDescription { get; set; }=""; [StringLength(4000)] public string Technologies { get; set; }="";
    [Url,StringLength(500)] public string? RepositoryUrl { get; set; } [Url,StringLength(500)] public string? DocumentationUrl { get; set; } [Url,StringLength(500)] public string? CommunicationUrl { get; set; }
    [Range(0,999999999)] public decimal EstimatedBudget { get; set; } public string Currency { get; set; }="TRY"; [StringLength(4000)] public string EquipmentNeeds { get; set; }=""; [StringLength(4000)] public string SponsorshipNeeds { get; set; }=""; [StringLength(4000)] public string PreparationNotes { get; set; }="";
}
public sealed class CompetitionOpeningInput { public Guid? Id { get; set; } public Guid TeamId { get; set; } public Guid Version { get; set; } public Guid TeamVersion { get; set; } [Required,StringLength(180)] public string Role { get; set; }=""; [StringLength(4000)] public string Skills { get; set; }=""; [StringLength(4000)] public string Description { get; set; }=""; [Range(1,100)] public int Seats { get; set; }=1; public DateTime? Deadline { get; set; } public TeamOpeningStatus Status { get; set; } }
public sealed class CompetitionApplicationInput { public Guid OpeningId { get; set; } [Required,StringLength(4000)] public string Motivation { get; set; }=""; [StringLength(4000)] public string Experience { get; set; }=""; [Url,StringLength(500)] public string? PortfolioUrl { get; set; } }
public sealed class CompetitionRegistrationInput { public Guid TeamId { get; set; } public Guid Version { get; set; } public Guid TeamVersion { get; set; } public TeamRegistrationStatus Status { get; set; } [StringLength(180)] public string Number { get; set; }=""; public DateTime? SubmittedAt { get; set; } public DateTime? ResultAt { get; set; } [StringLength(4000)] public string EvaluationNotes { get; set; }=""; [StringLength(4000)] public string Achievement { get; set; }=""; [StringLength(4000)] public string Award { get; set; }=""; public bool ResultVerified { get; set; } }
public sealed class CompetitionChecklistInput { public Guid? Id { get; set; } public Guid TeamId { get; set; } public Guid Version { get; set; } public Guid TeamVersion { get; set; } [Required,StringLength(180)] public string Title { get; set; }=""; [StringLength(4000)] public string Description { get; set; }=""; public Guid? ResponsibleId { get; set; } public DateTime? DueAt { get; set; } public bool IsRequired { get; set; }=true; public ChecklistStatus Status { get; set; } }
public sealed class CompetitionStageInput { public Guid? Id { get; set; } public Guid CompetitionId { get; set; } public Guid Version { get; set; } public Guid CompetitionVersion { get; set; } [Required,StringLength(180)] public string Title { get; set; }=""; public int Order { get; set; } public DateTime? StartsAt { get; set; } public DateTime? Deadline { get; set; } public bool IsArchived { get; set; } }
public sealed class CompetitionStageResultInput { public Guid? Id { get; set; } public Guid TeamId { get; set; } public Guid StageId { get; set; } public Guid Version { get; set; } public Guid TeamVersion { get; set; } [Required,StringLength(4000)] public string Result { get; set; }=""; public bool IsVerified { get; set; } public DateTime? ResultAt { get; set; } }
public sealed class CompetitionFilter { public string? Q { get; set; } public Guid? TermId { get; set; } public Guid? CategoryId { get; set; } public CompetitionStatus? Status { get; set; } public Guid? OwnerId { get; set; } public DateTime? From { get; set; } public DateTime? To { get; set; } public bool Archived { get; set; } public int Page { get; set; }=1; }