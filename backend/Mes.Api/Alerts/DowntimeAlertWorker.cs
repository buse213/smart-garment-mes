using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Alerts;

/// <summary>Notifies the maintenance team when a station stays stopped for too long.</summary>
public class DowntimeAlertWorker(
    IServiceScopeFactory scopes, IConfiguration configuration, ILogger<DowntimeAlertWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var limit = TimeSpan.FromSeconds(configuration.GetValue("Alerts:AfterSeconds", 300));
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await SendAlertsAsync(limit, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Downtime alert failed, will retry: {Message}", ex.Message);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendAlertsAsync(TimeSpan limit, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MesDbContext>();
        var alerts = scope.ServiceProvider.GetRequiredService<AlertClient>();

        var stoppedBefore = DateTime.UtcNow - limit;
        var downtimes = await db.Downtimes
            .Where(x => x.EndedAt == null && x.AlertedAt == null && x.StartedAt <= stoppedBefore)
            .ToListAsync(cancellationToken);

        foreach (var downtime in downtimes)
        {
            var duration = DateTime.UtcNow - downtime.StartedAt;

            await alerts.SendAsync(
                $"{downtime.Station} is stopped",
                $"Reason: {Describe(downtime.Reason)}. Stopped for {Format(duration)}.",
                cancellationToken);

            downtime.AlertedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Alert sent: {Station} is stopped ({Reason})", downtime.Station, downtime.Reason);
        }
    }

    private static string Describe(DowntimeReason reason) => reason switch
    {
        DowntimeReason.ThreadBreak => "thread break",
        DowntimeReason.NeedleBreak => "needle break",
        DowntimeReason.MachineFault => "machine fault",
        DowntimeReason.MaterialShortage => "material shortage",
        _ => reason.ToString()
    };

    private static string Format(TimeSpan duration) =>
        duration.TotalMinutes >= 1 ? $"{(int)duration.TotalMinutes} min" : $"{(int)duration.TotalSeconds} s";
}