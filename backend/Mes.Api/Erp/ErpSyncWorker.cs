using Mes.Core;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Erp;

/// <summary>
/// Pulls open production orders from the ERP and reports finished ones back.
/// If the ERP is down, production goes on and the report is sent on a later run.
/// </summary>
public class ErpSyncWorker(IServiceScopeFactory scopes, ILogger<ErpSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            await TryAsync("import", ImportOrdersAsync, stoppingToken);
            await TryAsync("report", ReportCompletedAsync, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task TryAsync(
        string step, Func<MesDbContext, ErpClient, CancellationToken, Task> action, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            await action(
                scope.ServiceProvider.GetRequiredService<MesDbContext>(),
                scope.ServiceProvider.GetRequiredService<ErpClient>(),
                stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("ERP {Step} failed, will retry: {Message}", step, ex.Message);
        }
    }

    private async Task ImportOrdersAsync(MesDbContext db, ErpClient erp, CancellationToken cancellationToken)
    {
        var orders = await erp.GetOpenOrdersAsync(cancellationToken);
        var numbers = orders.Select(x => x.Number).ToList();

        var known = await db.WorkOrders
            .Where(x => x.ErpOrderNo != null && numbers.Contains(x.ErpOrderNo))
            .Select(x => x.ErpOrderNo)
            .ToListAsync(cancellationToken);

        foreach (var order in orders.Where(x => !known.Contains(x.Number)))
        {
            db.WorkOrders.Add(new WorkOrder
            {
                OrderNo = $"ERP-{order.Number}",
                ErpOrderNo = order.Number,
                ProductName = order.ProductName,
                Quantity = order.Quantity,
                DueDate = order.DueDate,
                Operations = StandardRoute.CreateOperations()
            });
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Imported production order {Number} from the ERP", order.Number);
        }
    }

    private async Task ReportCompletedAsync(MesDbContext db, ErpClient erp, CancellationToken cancellationToken)
    {
        var finished = await db.WorkOrders
            .Where(x => x.ErpOrderNo != null
                && x.Status == WorkOrderStatus.Completed
                && x.ReportedToErpAt == null)
            .ToListAsync(cancellationToken);

        foreach (var order in finished)
        {
            // Safe to repeat: the ERP adds a completed order to stock only once.
            await erp.ReportCompletedAsync(order.ErpOrderNo!, order.Quantity, cancellationToken);

            order.ReportedToErpAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Reported {Number} to the ERP: {Quantity} pieces", order.ErpOrderNo, order.Quantity);
        }
    }
}