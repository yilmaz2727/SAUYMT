using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Membership;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Identity;

namespace SAUYMT.Infrastructure.Persistence;

public sealed class DatabaseInitializer(ClubDbContext db, UserManager<ApplicationUser> users, RoleManager<ApplicationRole> roles, IConfiguration config)
{
    public async Task InitializeAsync(bool development, CancellationToken ct = default)
    {
        foreach (var role in ClubRoles.All)
            if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new() { Name = role }));
        var email = config["Bootstrap:Email"];
        var password = config["Bootstrap:Password"];
        if (!await users.Users.AnyAsync(ct))
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Set Bootstrap__Email and Bootstrap__Password for initial administrator provisioning. No default password exists.");
            var id = Guid.NewGuid();
            var admin = new ApplicationUser
            {
                Id = id, UserName = email, Email = email, EmailConfirmed = true,
                Profile = new() { Id = id, FirstName = "Kulüp", LastName = "Yöneticisi", StudentNumber = "ADMIN", Department = "Yazılım Mühendisliği", ClubTitle = "Sistem Yöneticisi" }
            };
            Check(await users.CreateAsync(admin, password));
            Check(await users.AddToRoleAsync(admin, ClubRoles.SuperAdmin));
        }
        if (!development || !config.GetValue<bool>("Seed:Enabled") || await db.Terms.AnyAsync(ct)) return;
        var administrator = await users.Users.Include(x => x.Profile).OrderBy(x => x.Id).FirstAsync(ct);
        var today = DateTimeOffset.UtcNow;
        var year = today.Month >= 9 ? today.Year : today.Year - 1;
        var term = new AcademicTerm { Name = $"{year}–{year + 1}", StartsOn = new(year, 9, 1), EndsOn = new(year + 1, 8, 31), IsActive = true };
        var committees = new[]
        {
            new Committee { Name = "Etkinlik Birimi", Description = "Fikirden sahneye, birlikte üretiyoruz.", Color = "#137c66" },
            new Committee { Name = "Sponsorluk Birimi", Description = "Sürdürülebilir iş birlikleri.", Color = "#bf8b30" },
            new Committee { Name = "Yarışma Hazırlık Birimi", Description = "Takım ruhuyla yeni hedeflere.", Color = "#6c62b5" },
            new Committee { Name = "Medya ve Tasarım Birimi", Description = "Topluluğun yaratıcı yüzü.", Color = "#c26679" }
        };
        db.Terms.Add(term); db.Committees.AddRange(committees);
        foreach (var committee in committees)
            db.Memberships.Add(new() { Committee = committee, Term = term, UserId = administrator.Id, IsLeader = true });
        var start = today.AddDays(5).Date.AddHours(10);
        var clubEvent = new ClubEvent
        {
            Term = term, Committee = committees[0], ResponsibleId = administrator.Id,
            Title = "Örnek · Yazılıma Birlikte Başlıyoruz", Description = "Geliştirme ortamı örnek kaydıdır. Gerçek bir etkinlik duyurusu değildir.",
            Type = "Atölye", Location = "Örnek · Teknoloji Fakültesi", StartsAt = new(start, TimeSpan.Zero), EndsAt = new(start.AddHours(2), TimeSpan.Zero),
            ExpectedParticipants = 80, EstimatedBudget = 2500, Status = EventStatus.Preparing,
            Checklist = ChecklistProgress.Defaults.Select((title, i) => new EventChecklistItem { Title = title, Status = i < 5 ? ChecklistStatus.Completed : ChecklistStatus.Pending, CompletedAt = i < 5 ? today : null }).ToList()
        };
        db.Events.Add(clubEvent);
        db.WorkItems.Add(new() { Title = "Örnek · Atölye hazırlıklarını koordine et", Description = "Geliştirme örneği", Committee = committees[0], Term = term, Event = clubEvent, DueAt = today.AddDays(3), Priority = Priority.High, Assignments = [new() { UserId = administrator.Id }] });
        db.Announcements.Add(new() { Term = term, Title = "Çalışma alanımıza hoş geldin", Body = "Bu kayıt geliştirme verisidir. Komitelerini düzenleyerek ve ekibini ekleyerek başlayabilirsin." });
        await db.SaveChangesAsync(ct);
    }
    public static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
