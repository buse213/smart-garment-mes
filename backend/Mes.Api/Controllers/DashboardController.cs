using Mes.Api.Contracts;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(MesDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get()
    {
        var scans = await db.BundleScans
            .AsNoTracking()
            .Include(x => x.Bundle)
            .Include(x => x.WorkOrderOperation)
            .OrderByDescending(x => x.Id)
            .Take(8)
            .ToListAsync();

        if (scans.Count == 0)
        {
            return NotFound(new { message = "No production data yet." });
        }

        var orderId = scans[0].Bundle.WorkOrderId;
        var order = await db.WorkOrders
            .AsNoTracking()
            .Include(x => x.Operations)
            .FirstAsync(x => x.Id == orderId);

        var stations = GetStations(order);

        return new DashboardResponse(
            order.OrderNo, order.ProductName, order.Status.ToString(),
            order.Quantity, stations[^1].Completed, stations,
            await GetQualityAsync(order),
            scans.Select(x => new RecentScanResponse(
                DateTime.SpecifyKind(x.ScannedAt, DateTimeKind.Utc),
                x.WorkOrderOperation.Type.ToString(),
                x.Bundle.Code,
                x.Bundle.Quantity)).ToList());
    }

    private async Task<QualityResponse> GetQualityAsync(WorkOrder order)
    {
        var control = order.Operations.First(x => x.Type == OperationType.QualityControl);

        // Only bundles that passed quality control, so the rate matches the checked pieces.
        var defects = await db.Defects
            .AsNoTracking()
            .Where(x => x.Bundle.WorkOrderId == order.Id
                && x.Bundle.LastCompletedSequence >= control.Sequence)
            .GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync();

        return new QualityResponse(
            control.CompletedQuantity,
            defects.Sum(x => x.Quantity),
            defects
                .OrderByDescending(x => x.Quantity)
                .Select(x => new DefectCountResponse(x.Type.ToString(), x.Quantity))
                .ToList());
    }

    private static List<StationResponse> GetStations(WorkOrder order)
    {
        var operations = order.Operations.OrderBy(x => x.Sequence).ToList();

        // Pieces waiting = finished by the previous station but not by this one.
        var waiting = operations
            .Select((x, i) =>
                (i == 0 ? order.Quantity : operations[i - 1].CompletedQuantity) - x.CompletedQuantity)
            .ToList();

        // The first station's queue is work not started yet, so it is not a bottleneck.
        var longestQueue = waiting.Skip(1).DefaultIfEmpty(0).Max();
        var hasBottleneck = longestQueue * 4 > order.Quantity;

        return operations
            .Select((x, i) => new StationResponse(
                x.Type.ToString(), x.CompletedQuantity, waiting[i],
                hasBottleneck && i > 0 && waiting[i] == longestQueue))
            .ToList();
    }
}