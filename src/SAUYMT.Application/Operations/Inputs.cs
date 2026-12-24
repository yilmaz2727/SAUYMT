using System.ComponentModel.DataAnnotations;
using SAUYMT.Application.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Application.Operations;

public sealed class EventInput
{
    public Guid Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(180), Display(Name = "Etkinlik adı")] public string Title { get; set; } = "";
    [StringLength(4000), Display(Name = "Açıklama")] public string Description { get; set; } = "";
    [Required, Display(Name = "Komite")] public Guid CommitteeId { get; set; }
    [Required, Display(Name = "Akademik dönem")] public Guid TermId { get; set; }
    [Required, StringLength(80), Display(Name = "Etkinlik türü")] public string Type { get; set; } = "Atölye";
    [Required, StringLength(200), Display(Name = "Konum")] public string Location { get; set; } = "";
    [Url, StringLength(500), Display(Name = "Çevrim içi bağlantı")] public string? OnlineUrl { get; set; }
    [Display(Name = "Başlangıç · İstanbul")] public DateTime StartsAt { get; set; } = ClubTime.Local(DateTimeOffset.UtcNow).Date.AddDays(1).AddHours(13);
    [Display(Name = "Bitiş · İstanbul")] public DateTime EndsAt { get; set; } = ClubTime.Local(DateTimeOffset.UtcNow).Date.AddDays(1).AddHours(15);
    [Display(Name = "Etkinlik sorumlusu")] public Guid ResponsibleId { get; set; }
    [Range(0, 100000), Display(Name = "Tahmini katılımcı")] public int ExpectedParticipants { get; set; }
    [Range(typeof(decimal), "0", "9999999999"), Display(Name = "Tahmini bütçe (₺)")] public decimal EstimatedBudget { get; set; }
    [EnumDataType(typeof(EventStatus)), Display(Name = "Durum")] public EventStatus Status { get; set; }
}

public sealed class WorkInput
{
    [Display(Name="Yarışma")] public Guid? CompetitionId { get; set; }
    [Display(Name="Yarışma takımı")] public Guid? CompetitionTeamId { get; set; }
    [Display(Name="Medya talebi")] public Guid? MediaRequestId { get; set; }
    public Guid Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(180), Display(Name = "Görev başlığı")] public string Title { get; set; } = "";
    [StringLength(4000), Display(Name = "Açıklama")] public string Description { get; set; } = "";
    [Display(Name = "Komite")] public Guid CommitteeId { get; set; }
    [Display(Name = "Akademik dönem")] public Guid TermId { get; set; }
    [Display(Name = "İlgili etkinlik")] public Guid? EventId { get; set; }
    [Display(Name = "Sorumlu üyeler")] public List<Guid> AssigneeIds { get; set; } = [];
    [EnumDataType(typeof(Priority)), Display(Name = "Öncelik")] public Priority Priority { get; set; } = Priority.Normal;
    [Display(Name = "Son teslim · İstanbul")] public DateTime DueAt { get; set; } = ClubTime.Local(DateTimeOffset.UtcNow).Date.AddDays(3).AddHours(18);
}

public sealed class ChecklistInput
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(180), Display(Name = "Kontrol maddesi")] public string Title { get; set; } = "";
    [StringLength(2000), Display(Name = "Açıklama")] public string Description { get; set; } = "";
    [Display(Name = "Sorumlu")] public Guid? ResponsibleId { get; set; }
    [Display(Name = "Son teslim · İstanbul")] public DateTime? DueAt { get; set; }
    [Display(Name = "Zorunlu")] public bool IsRequired { get; set; } = true;
    [EnumDataType(typeof(ChecklistStatus)), Display(Name = "Durum")] public ChecklistStatus Status { get; set; }
}
