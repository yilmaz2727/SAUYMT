using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;

namespace SAUYMT.Domain.Competitions;

public enum CompetitionStatus { [Display(Name="Yeni keşfedildi")] Discovered, [Display(Name="Araştırılıyor")] Researching, [Display(Name="Değerlendirme bekliyor")] PendingEvaluation, [Display(Name="Katılım önerildi")] Recommended, [Display(Name="Katılım onaylandı")] Approved, [Display(Name="Uygun görülmedi")] Rejected, [Display(Name="Sonraki dönem")] Deferred, [Display(Name="Arşivlendi")] Archived }
public enum CompetitionMode { [Display(Name="Fiziksel")] Physical, [Display(Name="Çevrim içi")] Online, [Display(Name="Hibrit")] Hybrid }
public enum TeamRegistrationStatus { [Display(Name="Takım oluşturuluyor")] Forming, [Display(Name="Proje fikri hazırlanıyor")] Idea, [Display(Name="Başvuru hazırlanıyor")] Preparing, [Display(Name="Başvuru tamamlandı")] Complete, [Display(Name="Başvuru gönderildi")] Submitted, [Display(Name="Sonuç bekleniyor")] Waiting, [Display(Name="Kabul edildi")] Accepted, [Display(Name="Ön elemeyi geçti")] PreliminaryPassed, [Display(Name="Finalist")] Finalist, [Display(Name="Tamamlandı")] Completed, [Display(Name="Elendi")] Eliminated, [Display(Name="Geri çekildi")] Withdrawn }
public enum TeamOpeningStatus { [Display(Name="Açık")] Open, [Display(Name="Kapalı")] Closed }
public enum TeamApplicationStatus { [Display(Name="Bekliyor")] Pending, [Display(Name="Kabul edildi")] Accepted, [Display(Name="Reddedildi")] Rejected, [Display(Name="Geri çekildi")] Withdrawn }

public sealed class CompetitionCategory : Entity { public string Name { get; set; }=""; public string NormalizedName { get; set; }=""; public bool IsActive { get; set; }=true; }
public sealed class Competition : Entity
{
    public Guid CommitteeId { get; set; } public Committee Committee { get; set; }=null!;
    public Guid TermId { get; set; } public AcademicTerm Term { get; set; }=null!;
    public Guid CategoryId { get; set; } public CompetitionCategory Category { get; set; }=null!;
    public string Title { get; set; }=""; public string Organizer { get; set; }=""; public string Description { get; set; }="";
    public string? OfficialUrl { get; set; } public string? ApplicationUrl { get; set; } public string? SpecificationUrl { get; set; }
    public DateTimeOffset? ApplicationOpensAt { get; set; } public DateTimeOffset? ApplicationDeadline { get; set; } public DateTimeOffset? StartsAt { get; set; } public DateTimeOffset? EndsAt { get; set; } public DateTimeOffset? ResultAt { get; set; }
    public string Country { get; set; }=""; public string City { get; set; }=""; public CompetitionMode Mode { get; set; }
    public int MinimumTeamSize { get; set; }=1; public int MaximumTeamSize { get; set; }=5; public bool AllowMultipleTeamsPerMember { get; set; }
    public string ParticipationConditions { get; set; }=""; public decimal ApplicationFee { get; set; } public string Currency { get; set; }="TRY";
    public string Rewards { get; set; }=""; public string RequiredSkills { get; set; }=""; public string SuggestedTechnologies { get; set; }="";
    public Guid ResearchOwnerId { get; set; } public MemberProfile ResearchOwner { get; set; }=null!; public string ResearchNotes { get; set; }="";
    public DateTimeOffset? LastVerifiedAt { get; set; } public CompetitionStatus Status { get; set; } public bool IsArchived { get; set; }
    public List<CompetitionTeam> Teams { get; set; }=[]; public List<CompetitionStage> Stages { get; set; }=[]; public List<CompetitionEvaluation> Evaluations { get; set; }=[];
}
public sealed class CompetitionEvaluation : Entity
{
    public Guid CompetitionId { get; set; } public Competition Competition { get; set; }=null!;
    public Guid ReviewerId { get; set; } public MemberProfile Reviewer { get; set; }=null!;
    public int ExpertiseFit { get; set; } public int TeamFeasibility { get; set; } public int PreparationTime { get; set; } public int CostScore { get; set; } public int TechnicalFit { get; set; } public int AcademicValue { get; set; } public int CareerValue { get; set; } public int AwardPotential { get; set; }
    public string Notes { get; set; }=""; public CompetitionStatus Decision { get; set; }
}
public sealed class CompetitionStage : Entity { public Guid CompetitionId { get; set; } public Competition Competition { get; set; }=null!; public string Title { get; set; }=""; public int Order { get; set; } public DateTimeOffset? StartsAt { get; set; } public DateTimeOffset? Deadline { get; set; } public bool IsArchived { get; set; } }
public sealed class CompetitionTeam : Entity
{
    public Guid CompetitionId { get; set; } public Competition Competition { get; set; }=null!;
    public Guid CommitteeId { get; set; } public Guid TermId { get; set; }
    public string Name { get; set; }=""; public Guid CaptainId { get; set; } public MemberProfile Captain { get; set; }=null!;
    public string Mentor { get; set; }=""; public string ProjectName { get; set; }=""; public string ProjectDescription { get; set; }=""; public string Technologies { get; set; }="";
    public string? RepositoryUrl { get; set; } public string? DocumentationUrl { get; set; } public string? CommunicationUrl { get; set; }
    public decimal EstimatedBudget { get; set; } public string Currency { get; set; }="TRY"; public string EquipmentNeeds { get; set; }=""; public string SponsorshipNeeds { get; set; }=""; public string PreparationNotes { get; set; }=""; public bool IsArchived { get; set; }
    public List<CompetitionTeamMember> Members { get; set; }=[]; public List<CompetitionTeamOpening> Openings { get; set; }=[]; public List<CompetitionChecklistItem> Checklist { get; set; }=[]; public CompetitionTeamRegistration Registration { get; set; }=null!;
    public int PreparationPercent => ChecklistProgress.Calculate(Checklist.Select(x=>x.Status));
}
public sealed class CompetitionTeamMember : Entity { public Guid TeamId { get; set; } public CompetitionTeam Team { get; set; }=null!; public Guid UserId { get; set; } public MemberProfile User { get; set; }=null!; public string Role { get; set; }="Üye"; public bool IsActive { get; set; }=true; }
public sealed class CompetitionTeamOpening : Entity { public Guid TeamId { get; set; } public CompetitionTeam Team { get; set; }=null!; public string Role { get; set; }=""; public string Skills { get; set; }=""; public string Description { get; set; }=""; public int Seats { get; set; }=1; public DateTimeOffset? Deadline { get; set; } public TeamOpeningStatus Status { get; set; } public List<CompetitionTeamApplication> Applications { get; set; }=[]; }
public sealed class CompetitionTeamApplication : Entity { public Guid OpeningId { get; set; } public CompetitionTeamOpening Opening { get; set; }=null!; public Guid UserId { get; set; } public MemberProfile User { get; set; }=null!; public string Motivation { get; set; }=""; public string Experience { get; set; }=""; public string? PortfolioUrl { get; set; } public TeamApplicationStatus Status { get; set; } public Guid? ReviewedById { get; set; } public MemberProfile? ReviewedBy { get; set; } public DateTimeOffset? ReviewedAt { get; set; } public string ReviewNotes { get; set; }=""; }
public sealed class CompetitionTeamRegistration : Entity { public Guid TeamId { get; set; } public CompetitionTeam Team { get; set; }=null!; public TeamRegistrationStatus Status { get; set; } public string Number { get; set; }=""; public DateTimeOffset? SubmittedAt { get; set; } public DateTimeOffset? ResultAt { get; set; } public string EvaluationNotes { get; set; }=""; public string Achievement { get; set; }=""; public string Award { get; set; }=""; public bool ResultVerified { get; set; } public Guid? VerifiedById { get; set; } public MemberProfile? VerifiedBy { get; set; } public DateTimeOffset? VerifiedAt { get; set; } }
public sealed class CompetitionTeamStageResult : Entity { public Guid TeamId { get; set; } public CompetitionTeam Team { get; set; }=null!; public Guid StageId { get; set; } public CompetitionStage Stage { get; set; }=null!; public string Result { get; set; }=""; public bool IsVerified { get; set; } public DateTimeOffset? ResultAt { get; set; } public Guid RecordedById { get; set; } public MemberProfile RecordedBy { get; set; }=null!; }
public sealed class CompetitionChecklistItem : Entity { public Guid TeamId { get; set; } public CompetitionTeam Team { get; set; }=null!; public string Title { get; set; }=""; public string Description { get; set; }=""; public Guid? ResponsibleId { get; set; } public MemberProfile? Responsible { get; set; } public DateTimeOffset? DueAt { get; set; } public bool IsRequired { get; set; }=true; public ChecklistStatus Status { get; set; } public DateTimeOffset? CompletedAt { get; set; } }