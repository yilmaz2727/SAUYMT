using System.ComponentModel.DataAnnotations;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;

namespace SAUYMT.Web.Models;

public sealed class LoginModel
{
    [Required, EmailAddress, Display(Name = "E-posta adresi")] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Parola")] public string Password { get; set; } = "";
    [Display(Name = "Beni hatırla")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public sealed class PasswordModel
{
    [Required, DataType(DataType.Password), Display(Name = "Mevcut parola")] public string CurrentPassword { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Yeni parola")] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword)), DataType(DataType.Password), Display(Name = "Yeni parola (tekrar)")] public string ConfirmPassword { get; set; } = "";
}
public sealed class CommitteeInput
{
    [Display(Name="Yarışma operasyonlarını bu komite yönetsin")] public bool IsCompetition {get;set;}
    [Display(Name="Medya operasyonlarını bu komite yönetsin")] public bool IsMedia {get;set;}
    [Display(Name="Sponsorluk operasyonlarını bu komite yönetsin")] public bool IsSponsorship {get;set;}
    public Guid Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(120), Display(Name = "Komite adı")] public string Name { get; set; } = "";
    [StringLength(2000), Display(Name = "Açıklama")] public string Description { get; set; } = "";
    [Required, RegularExpression("^#[a-fA-F0-9]{6}$"), Display(Name = "Komite rengi")] public string Color { get; set; } = "#137c66";
    [Display(Name = "Aktif")] public bool IsActive { get; set; } = true;
}
public sealed class TermInput
{
    public Guid Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(40), Display(Name = "Dönem adı")] public string Name { get; set; } = "";
    [Display(Name = "Başlangıç"), DataType(DataType.Date)] public DateOnly StartsOn { get; set; } = new(DateTime.Today.Year, 9, 1);
    [Display(Name = "Bitiş"), DataType(DataType.Date)] public DateOnly EndsOn { get; set; } = new(DateTime.Today.Year + 1, 8, 31);
    [Display(Name = "Aktif dönem")] public bool IsActive { get; set; }
    [Display(Name = "Arşivle (salt okunur)")] public bool IsArchived { get; set; }
}
public sealed class UserInput
{
    public Guid Id { get; set; }
    public Guid Version { get; set; }
    [Required, EmailAddress, Display(Name = "E-posta")] public string Email { get; set; } = "";
    [Required, StringLength(80), Display(Name = "Ad")] public string FirstName { get; set; } = "";
    [Required, StringLength(80), Display(Name = "Soyad")] public string LastName { get; set; } = "";
    [Required, StringLength(30), Display(Name = "Öğrenci numarası")] public string StudentNumber { get; set; } = "";
    [StringLength(120), Display(Name = "Bölüm")] public string Department { get; set; } = "";
    [Range(0, 8), Display(Name = "Sınıf")] public int Year { get; set; }
    [StringLength(100), Display(Name = "Kulüp görevi")] public string ClubTitle { get; set; } = "Üye";
    [Phone, Display(Name = "Telefon")] public string? PhoneNumber { get; set; }
    [Display(Name = "Rol")] public string Role { get; set; } = ClubRoles.Member;
    [DataType(DataType.Password), Display(Name = "İlk giriş parolası (en az 12 karakter)")] public string? InitialPassword { get; set; }
    [Display(Name = "Aktif")] public bool IsActive { get; set; } = true;
}
public sealed record PagedList<T>(List<T> Items, int Page, int Total, string? Query)
{
    public int PageCount => Math.Max(1, (int)Math.Ceiling(Total / 20m));
}
public sealed class DashboardModel
{
    public string Name { get; set; } = "";
    public AcademicTerm? Term { get; set; }
    public int EventCount { get; set; }
    public int PendingTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int MemberCount { get; set; }
    public List<ClubEvent> UpcomingEvents { get; set; } = [];
    public List<WorkItem> MyTasks { get; set; } = [];
    public List<Announcement> Announcements { get; set; } = [];
    public List<CommitteeLoad> Workload { get; set; } = [];
    public List<AuditLog> Activities { get; set; } = [];
}
public sealed record CommitteeLoad(string Name, string Color, int Open, int Total);
public sealed record EventMediaSummary(Guid Id,string Title,SAUYMT.Domain.Media.MediaContentType ContentType,SAUYMT.Domain.Media.MediaStage Stage,DateTimeOffset? DueAt,bool Approved,int PublishedPlans);
public sealed record FailureModel(string Message, string? RequestId = null);
public sealed class WorkDetailsModel
{
    public WorkItem Work { get; set; } = null!;
    public List<WorkStatusHistory> History { get; set; } = [];
    public List<Document> Documents { get; set; } = [];
    public bool CanManage { get; set; }
    public bool CanChangeStatus { get; set; }
}
