using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SAUYMT.Application.Abstractions;
using SAUYMT.Infrastructure.Notifications;

namespace SAUYMT.Web.Notifications;

[Authorize]
public sealed class NotificationHub : Hub;

public sealed class SignalRNotificationPush(IHubContext<NotificationHub> hub, ILogger<SignalRNotificationPush> logger) : INotificationPush
{
    public async Task SendAsync(Guid userId, CancellationToken ct = default)
    {
        try { await hub.Clients.User(userId.ToString()).SendAsync("NotificationsChanged", cancellationToken: ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning("Notification transport failed for a saved notification."); }
    }
}

public sealed class ReminderWorker(IServiceScopeFactory scopes, ILogger<ReminderWorker> logger,Microsoft.Extensions.Configuration.IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Clamp(configuration.GetValue<int?>("Reminders:IntervalMinutes")??5,1,60)));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<ReminderProcessor>().RunAsync(stoppingToken);await scope.ServiceProvider.GetRequiredService<SponsorshipReminderProcessor>().RunAsync(stoppingToken);await scope.ServiceProvider.GetRequiredService<SAUYMT.Application.Integration.Phase3ReminderProcessor>().RunAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError("Reminder processing failed; will retry on the next interval."); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
