using Microsoft.EntityFrameworkCore;
using Npgsql;
using SAUYMT.Application.Abstractions;
using SAUYMT.Domain.Operations;
using SAUYMT.Domain.Tasks;
using SAUYMT.Infrastructure.Persistence;

namespace SAUYMT.Infrastructure.Notifications;

public sealed class ReminderProcessor(ClubDbContext db, TimeProvider clock, INotificationPush push)
{
    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var tasks = await db.WorkItems.AsNoTracking().Include(x => x.Assignments)
            .Where(x => !x.IsArchived && !x.Term.IsArchived && x.DueAt < now.AddDays(1) && x.Status != WorkStatus.Completed && x.Status != WorkStatus.Cancelled).ToListAsync(ct);
        var count = 0;
        foreach (var task in tasks)
        foreach (var assignment in task.Assignments)
        {
            var key = $"deadline:{task.Id}:{task.DueAt.UtcTicks}:{(task.DueAt < now ? "overdue" : "soon")}";
            if (await db.Notifications.AnyAsync(x => x.UserId == assignment.UserId && x.DeduplicationKey == key, ct)) continue;
            var notification = new Notification { UserId = assignment.UserId, Title = $"{(task.DueAt < now ? "Geciken görev" : "Teslim tarihi yaklaşıyor")}: {task.Title}", Link = $"/Work/Details/{task.Id}", DeduplicationKey = key };
            db.Notifications.Add(notification);
            try { await db.SaveChangesAsync(ct); count++; await push.SendAsync(assignment.UserId, ct); }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            { db.Entry(notification).State = EntityState.Detached; }
        }
        return count;
    }
}
