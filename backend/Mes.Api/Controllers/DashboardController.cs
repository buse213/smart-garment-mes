using Mes.Api.Contracts;
using Mes.Core;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(MesDbContext db, IConfiguration configuration) : ControllerBase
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

        var stoppedStations = await db.Downtimes
            .Where(x => x.EndedAt == null)
            .Select(x => x.Station)
            .ToListAsync();

        var stations = GetStations(order, stoppedStations);
        var quality = await GetQualityAsync(order);

        return new DashboardResponse(
            order.OrderNo, order.ProductName, order.Status.ToString(),
            order.Quantity, stations[^1].Completed, stations,
            quality, await GetOeeAsync(order, quality),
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

    private async Task<OeeResponse?> GetOeeAsync(WorkOrder order, QualityResponse quality)
    {
        // The slowest station sets the pace of the line, so OEE is measured there.
        var station = order.Operations.MaxBy(x => x.StandardMinutes)!;

        if (station.CompletedQuantity == 0 || quality.Checked == 0)
        {
            return null;
        }

        // From the first finished bundle on the line to the last one at this station.
        var start = await db.BundleScans
            .Where(x => x.Bundle.WorkOrderId == order.Id)
            .MinAsync(x => x.ScannedAt);
        var end = await db.BundleScans
            .Where(x => x.WorkOrderOperationId == station.Id)
            .MaxAsync(x => x.ScannedAt);

        var downtimes = await db.Downtimes
            .AsNoTracking()
            .Where(x => x.Station == station.Type
                && x.StartedAt < end
                && (x.EndedAt == null || x.EndedAt > start))
            .ToListAsync();

        // Count only the part of each stop that falls inside the measured period.
        var stops = downtimes
            .Select(x => new
            {
                x.Reason,
                Duration = Earlier(x.EndedAt ?? end, end) - Later(x.StartedAt, start)
            })
            .ToList();

        var secondsPerMinute = configuration.GetValue("Production:SecondsPerStandardMinute", 60.0);
        var standardTime = TimeSpan.FromSeconds(
            station.CompletedQuantity * (double)station.StandardMinutes * secondsPerMinute);

        var oee = OeeCalculator.Calculate(
            end - start, TimeSpan.FromSeconds(stops.Sum(x => x.Duration.TotalSeconds)),
            standardTime, quality.Checked, quality.Defective);

        return new OeeResponse(
            station.Type.ToString(), oee.Value, oee.Availability, oee.Performance, oee.Quality,
            stops
                .GroupBy(x => x.Reason)
                .Select(g => new DowntimeCountResponse(
                    g.Key.ToString(), g.Count(), Math.Round(g.Sum(x => x.Duration.TotalSeconds), 1)))
                .OrderByDescending(x => x.Seconds)
                .ToList());
    }

    private static DateTime Earlier(DateTime a, DateTime b) => a < b ? a : b;

    private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;

    private static List<StationResponse> GetStations(
        WorkOrder order, List<OperationType> stoppedStations)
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
                hasBottleneck && i > 0 && waiting[i] == longestQueue,
                stoppedStations.Contains(x.Type)))
            .ToList();
    }
}