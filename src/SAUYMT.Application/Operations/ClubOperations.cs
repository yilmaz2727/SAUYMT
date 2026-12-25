using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SAUYMT.Application.Abstractions;
using SAUYMT.Application.Common;
using SAUYMT.Domain.Common;
using SAUYMT.Domain.Events;
using SAUYMT.Domain.Tasks;
using SAUYMT.Domain.Operations;
using SAUYMT.Application.Sponsorship;
using SAUYMT.Application.Integration;

namespace SAUYMT.Application.Operations;

public sealed class ClubOperations(IClubDbContext db, IClubAccess access, TimeProvider clock, INotificationPush push, IEventSponsorshipSync? sponsorship = null, Phase3WorkAccess? workAccess = null,IPhase3WorkflowHooks? workflows=null)
{
    public async Task<Guid> SaveEventAsync(EventInput input, CancellationToken ct = default)
    {
        Validate(input);
        ClubEvent entity;
        if (input.Id == Guid.Empty)
        {
            await RequireOpenAsync(input.CommitteeId, input.TermId, ct);
            entity = new() { CommitteeId = input.CommitteeId, TermId = input.TermId };
            db.Events.Add(entity);
            entity.Checklist = ChecklistProgress.Defaults.Select(title => new EventChecklistItem { Title = title, IsSponsorship = title == "Sponsor bulundu", MediaKind=title switch {"Afiş hazırlandı"=>MediaChecklistKind.PosterApproved,"Sosyal medya duyurusu yapıldı"=>MediaChecklistKind.AnnouncementPublished,"Sertifikalar hazırlandı"=>MediaChecklistKind.CertificatesApproved,_=>null} }).ToList();
        }
        else
        {
            entity = await db.Events.Include(x => x.Checklist).SingleAsync(x => x.Id == input.Id, ct);
            await RequireOpenAsync(entity.CommitteeId, entity.TermId, ct);
            MatchVersion(entity, input.Version);
            if (input.CommitteeId != entity.CommitteeId || input.TermId != entity.TermId)
                throw new BusinessRuleException("Etkinliğin komitesi ve dönemi değiştirilemez.");
        }
        if (entity.IsArchived) throw new BusinessRuleException("Arşivlenmiş etkinlik değiştirilemez.");
        await RequireMemberAsync(input.ResponsibleId, entity.CommitteeId, entity.TermId, ct);
        var start = ClubTime.ToUtc(input.StartsAt);
        var end = ClubTime.ToUtc(input.EndsAt);
        if (end <= start) throw new BusinessRuleException("Bitiş, başlangıçtan sonra olmalıdır.");
        if (input.OnlineUrl is { Length: > 0 } url && !IsWebUrl(url)) throw new BusinessRuleException("Yalnızca HTTP/HTTPS bağlantıları kullanılabilir.");
        if (input.Status == EventStatus.Ready && entity.Checklist.Any(x => x.IsRequired && x.Status == ChecklistStatus.Pending))
            throw new BusinessRuleException("Hazır durumuna geçmek için zorunlu kontrol maddelerini tamamlayın veya uygulanamaz olarak işaretleyin.");
        var previousStart=entity.StartsAt;var previousEnd=entity.EndsAt;var previousStatus=entity.Status;
        entity.Title = input.Title.Trim(); entity.Description = input.Description?.Trim() ?? "";
        entity.Type = input.Type.Trim(); entity.Location = input.Location.Trim(); entity.OnlineUrl = input.OnlineUrl;
        entity.StartsAt = start; entity.EndsAt = end; entity.ResponsibleId = input.ResponsibleId;
        entity.ExpectedParticipants = input.ExpectedParticipants; entity.EstimatedBudget = input.EstimatedBudget; entity.Status = input.Status;
        if(sponsorship!=null&&input.Id!=Guid.Empty)await sponsorship.EventChangedAsync(entity,previousStart,previousEnd,previousStatus,ct);
        await db.SaveChangesAsync(ct);
        if(sponsorship!=null)await sponsorship.PushChangesAsync(ct);
        return entity.Id;
    }

    public async Task SaveChecklistAsync(ChecklistInput input, CancellationToken ct = default)
    {
        Validate(input);
        var parent = await db.Events.SingleAsync(x => x.Id == input.EventId, ct);
        await RequireOpenAsync(parent.CommitteeId, parent.TermId, ct);
        if (parent.IsArchived) throw new BusinessRuleException("Arşivlenmiş etkinlik değiştirilemez.");
        var item = input.Id == Guid.Empty ? new EventChecklistItem { EventId = parent.Id } :
            await db.ChecklistItems.SingleAsync(x => x.Id == input.Id && x.EventId == parent.Id, ct);
        if (input.Id != Guid.Empty) MatchVersion(item, input.Version); else db.ChecklistItems.Add(item);
        if(item.IsSponsorship&&sponsorship!=null)await sponsorship.ValidateChecklistAsync(parent.Id,input.Status,ct);
        if(item.MediaKind is {} kind&&workflows!=null)await workflows.ValidateEventChecklistAsync(parent.Id,kind,input.Status,ct);
        if (input.ResponsibleId.HasValue) await RequireMemberAsync(input.ResponsibleId.Value, parent.CommitteeId, parent.TermId, ct);
        if (parent.Status == EventStatus.Ready && input.IsRequired && input.Status == ChecklistStatus.Pending)
            throw new BusinessRuleException("Hazır etkinlikte zorunlu bir maddeyi açmadan önce etkinlik durumunu değiştirin.");
        item.Title = input.Title.Trim(); item.Description = input.Description?.Trim() ?? ""; item.ResponsibleId = input.ResponsibleId;
        item.DueAt = input.DueAt.HasValue ? ClubTime.ToUtc(input.DueAt.Value) : null;
        item.IsRequired = input.IsRequired; item.Status = input.Status;
        item.CompletedAt = input.Status == ChecklistStatus.Completed ? item.CompletedAt ?? clock.GetUtcNow() : null;
        // Touch the aggregate so simultaneous checklist/event edits conflict.
        parent.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    public async Task<Guid> SaveWorkAsync(WorkInput input, CancellationToken ct = default)
    {
        Validate(input);
        var item = input.Id == Guid.Empty ? new WorkItem { CommitteeId = input.CommitteeId, TermId = input.TermId } :
            await db.WorkItems.Include(x => x.Assignments).SingleAsync(x => x.Id == input.Id, ct);
        if(workAccess!=null)
        {
            await workAccess.ValidateSourceAsync(item,input.CompetitionId,input.CompetitionTeamId,input.MediaRequestId,input.EventId,ct);
            if(input.Id!=Guid.Empty&&(input.CompetitionId!=item.CompetitionId||input.CompetitionTeamId!=item.CompetitionTeamId||input.MediaRequestId!=item.MediaRequestId))throw new BusinessRuleException("Görevin kaynağı değiştirilemez.");
            item.CompetitionId=input.CompetitionId;item.CompetitionTeamId=input.CompetitionTeamId;item.MediaRequestId=input.MediaRequestId;
            await workAccess.RequireManageAsync(item,ct);await CheckOpenAsync(item.TermId,ct);
            if(!await db.Committees.AnyAsync(x=>x.Id==item.CommitteeId&&x.IsActive,ct))throw new BusinessRuleException("Komite aktif olmalıdır.");
        }
        else await RequireOpenAsync(item.CommitteeId, item.TermId, ct);
        if (input.Id != Guid.Empty)
        {
            MatchVersion(item, input.Version);
            if (input.CommitteeId != item.CommitteeId || input.TermId != item.TermId) throw new BusinessRuleException("Görevin komitesi ve dönemi değiştirilemez.");
        }
        else db.WorkItems.Add(item);
        if (item.IsArchived) throw new BusinessRuleException("Arşivlenmiş görev değiştirilemez.");
        if (input.EventId.HasValue && !await db.Events.AnyAsync(x => x.Id == input.EventId && x.CommitteeId == item.CommitteeId && x.TermId == item.TermId && !x.IsArchived, ct))
            throw new BusinessRuleException("Etkinlik aynı komite ve döneme ait olmalıdır.");
        var users = input.AssigneeIds.Distinct().ToArray();
        if (users.Length == 0) throw new BusinessRuleException("En az bir sorumlu üye seçin.");
        foreach (var user in users) { if(workAccess!=null)await workAccess.RequireAssigneeAsync(item,user,ct);else await RequireMemberAsync(user, item.CommitteeId, item.TermId, ct); }
        var added = users.Except(item.Assignments.Select(x => x.UserId)).ToArray();
        item.Assignments.RemoveAll(x => !users.Contains(x.UserId));
        foreach (var user in added)
        {
            var assignment = new WorkItemAssignment { WorkItemId = item.Id, UserId = user };
            item.Assignments.Add(assignment);
            // Explicitly mark new children Added: their application-generated IDs are non-default.
            db.WorkAssignments.Add(assignment);
            db.Notifications.Add(new Notification { UserId = user, Title = $"Yeni görev: {input.Title}", Link = $"/Work/Details/{item.Id}", DeduplicationKey = $"assignment:{item.Id}:{user}:{Guid.NewGuid()}" });
        }
        item.Title = input.Title.Trim(); item.Description = input.Description?.Trim() ?? ""; item.EventId = input.EventId;
        item.Priority = input.Priority; item.DueAt = ClubTime.ToUtc(input.DueAt);
        item.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        foreach (var user in added) await push.SendAsync(user, ct);
        return item.Id;
    }

    public async Task ChangeWorkStatusAsync(Guid id, Guid version, WorkStatus status, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(status)) throw new BusinessRuleException("Geçersiz durum.");
        var item = await db.WorkItems.Include(x => x.Assignments).SingleAsync(x => x.Id == id, ct);
        if(workAccess!=null)await workAccess.RequireReadAsync(item,ct);else await access.RequireAsync(item.CommitteeId, item.TermId, false, ct);
        if (!(workAccess!=null?await workAccess.CanManageAsync(item,ct):await access.CanAccessAsync(item.CommitteeId, item.TermId, true, ct)) && !item.Assignments.Any(x => x.UserId == access.UserId))
            throw new AccessDeniedException();
        await CheckOpenAsync(item.TermId, ct);
        if(workAccess!=null)await workAccess.RequireOpenSourceAsync(item,ct);
        if (item.IsArchived) throw new BusinessRuleException("Arşivlenmiş görev değiştirilemez.");
        MatchVersion(item, version);
        if (item.Status == status) return;
        if(status==WorkStatus.Completed&&workflows!=null)await workflows.ValidateWorkCompletionAsync(item.Id,ct);
        db.WorkHistory.Add(new() { WorkItemId = id, Previous = item.Status, Current = status });
        item.Status = status; item.CompletedAt = status == WorkStatus.Completed ? clock.GetUtcNow() : null;
        await db.SaveChangesAsync(ct);
    }

    public async Task ArchiveEventAsync(Guid id, Guid version, CancellationToken ct = default)
    {
        var entity = await db.Events.SingleAsync(x => x.Id == id, ct);
        await RequireOpenAsync(entity.CommitteeId, entity.TermId, ct); MatchVersion(entity, version);
        entity.IsArchived = true;
        if(sponsorship!=null)await sponsorship.EventChangedAsync(entity,entity.StartsAt,entity.EndsAt,entity.Status,ct);
        await db.SaveChangesAsync(ct);
        if(sponsorship!=null)await sponsorship.PushChangesAsync(ct);
    }

    public async Task ArchiveWorkAsync(Guid id, Guid version, CancellationToken ct = default)
    {
        var entity = await db.WorkItems.SingleAsync(x => x.Id == id, ct);
        if(workAccess!=null){await workAccess.RequireManageAsync(entity,ct);await CheckOpenAsync(entity.TermId,ct);}else await RequireOpenAsync(entity.CommitteeId, entity.TermId, ct); MatchVersion(entity, version);
        entity.IsArchived = true; await db.SaveChangesAsync(ct);
    }

    private async Task RequireOpenAsync(Guid committeeId, Guid termId, CancellationToken ct)
    {
        await access.RequireAsync(committeeId, termId, true, ct);
        await CheckOpenAsync(termId, ct);
        if (!await db.Committees.AnyAsync(x => x.Id == committeeId && x.IsActive, ct)) throw new BusinessRuleException("Komite aktif olmalıdır.");
    }
    private async Task CheckOpenAsync(Guid termId, CancellationToken ct)
    {
        if (!await db.Terms.AnyAsync(x => x.Id == termId && !x.IsArchived, ct)) throw new BusinessRuleException("Arşivlenmiş dönem değiştirilemez.");
    }
    private async Task RequireMemberAsync(Guid userId, Guid committeeId, Guid termId, CancellationToken ct)
    {
        if (!await db.Memberships.AnyAsync(x => x.UserId == userId && x.CommitteeId == committeeId && x.TermId == termId && x.User.IsActive, ct))
            throw new BusinessRuleException("Sorumlu, seçilen komitenin bu dönemdeki aktif üyesi olmalıdır.");
    }
    private static bool IsWebUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http";
    private static void Validate(object input) => Validator.ValidateObject(input, new ValidationContext(input), true);
    public static void MatchVersion(Entity entity, Guid version)
    {
        if (entity.Version != version) throw new BusinessRuleException("Kayıt başka bir kullanıcı tarafından değiştirildi. Sayfayı yenileyip tekrar deneyin.");
    }
}
