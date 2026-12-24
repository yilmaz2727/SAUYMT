using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Membership;

namespace SAUYMT.Domain.Events;

public enum EventStatus
{
    [Display(Name = "Fikir aşamasında")] Idea,
    [Display(Name = "Planlanıyor")] Planning,
    [Display(Name = "Onay bekliyor")] PendingApproval,
    [Display(Name = "Hazırlanıyor")] Preparing,
    [Display(Name = "Hazır")] Ready,
    [Display(Name = "Tamamlandı")] Completed,
    [Display(Name = "Ertelendi")] Postponed,
    [Display(Name = "İptal edildi")] Cancelled
}

public enum ChecklistStatus
{
    [Display(Name = "Yapılacak")] Pending,
    [Display(Name = "Tamamlandı")] Completed,
    [Display(Name = "Uygulanamaz")] NotApplicable
}

public enum MediaChecklistKind { PosterApproved, AnnouncementPublished, CertificatesApproved }

public sealed class ClubEvent : Entity
{
    public Guid TermId { get; set; }
    public AcademicTerm Term { get; set; } = null!;
    public Guid CommitteeId { get; set; }
    public Committee Committee { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "Atölye";
    public string Location { get; set; } = "";
    public string? OnlineUrl { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public Guid ResponsibleId { get; set; }
    public MemberProfile Responsible { get; set; } = null!;
    public int ExpectedParticipants { get; set; }
    public decimal EstimatedBudget { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Planning;
    public bool IsArchived { get; set; }
    public List<EventChecklistItem> Checklist { get; set; } = [];
    public int PreparationPercent => ChecklistProgress.Calculate(Checklist.Select(x => x.Status));
}

public sealed class EventChecklistItem : Entity
{
    public MediaChecklistKind? MediaKind { get; set; }
    public bool IsSponsorship { get; set; }
    public Guid EventId { get; set; }
    public ClubEvent Event { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid? ResponsibleId { get; set; }
    public MemberProfile? Responsible { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public bool IsRequired { get; set; } = true;
    public ChecklistStatus Status { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public static class ChecklistProgress
{
    public static int Calculate(IEnumerable<ChecklistStatus> statuses)
    {
        var applicable = statuses.Where(x => x != ChecklistStatus.NotApplicable).ToArray();
        return applicable.Length == 0 ? 0 : (int)Math.Round(100m * applicable.Count(x => x == ChecklistStatus.Completed) / applicable.Length);
    }

    public static readonly string[] Defaults =
    [
        "Konuk araştırması tamamlandı", "Konuk ile iletişime geçildi", "Konuk katılımı onaylandı",
        "Sponsor bulundu", "SKS başvurusu yapıldı", "SKS onayı alındı", "Salon rezervasyonu yapıldı",
        "Afiş hazırlandı", "Sosyal medya duyurusu yapıldı", "Katılım formu oluşturuldu",
        "Teknik hazırlıklar tamamlandı", "Sertifikalar hazırlandı", "Etkinlik gerçekleştirildi", "Etkinlik sonrası rapor hazırlandı"
    ];
}
