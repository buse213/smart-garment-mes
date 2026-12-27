using Mes.Api.Contracts;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api/stations/{station}/downtime")]
public class DowntimesController(MesDbContext db) : ControllerBase
{
    [HttpPost("start")]
    public async Task<ActionResult<DowntimeResponse>> Start(string station, StartDowntimeRequest request)
    {
        if (!TryParse<OperationType>(station, out var operation))
        {
            return NotFound(new { message = "Unknown station." });
        }

        if (!TryParse<DowntimeReason>(request.Reason, out var reason))
        {
            return BadRequest(new { message = "Unknown downtime reason." });
        }

        if (await FindOpenAsync(operation) is not null)
        {
            return Conflict(new { message = "Station is already stopped." });
        }

        var downtime = new Downtime { Station = operation, Reason = reason };
        db.Downtimes.Add(downtime);
        await db.SaveChangesAsync();

        return ToResponse(downtime);
    }

    [HttpPost("end")]
    public async Task<ActionResult<DowntimeResponse>> End(string station)
    {
        if (!TryParse<OperationType>(station, out var operation))
        {
            return NotFound(new { message = "Unknown station." });
        }

        var downtime = await FindOpenAsync(operation);

        if (downtime is null)
        {
            return Conflict(new { message = "Station is not stopped." });
        }

        downtime.EndedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ToResponse(downtime);
    }

    private Task<Downtime?> FindOpenAsync(OperationType station) =>
        db.Downtimes.FirstOrDefaultAsync(x => x.Station == station && x.EndedAt == null);

    private static bool TryParse<T>(string value, out T result) where T : struct, Enum =>
        Enum.TryParse(value, true, out result) && Enum.IsDefined(result);

    private static DowntimeResponse ToResponse(Downtime downtime)
    {
        var end = downtime.EndedAt ?? DateTime.UtcNow;

        return new DowntimeResponse(
            downtime.Station.ToString(), downtime.Reason.ToString(), downtime.EndedAt is null,
            Math.Round((end - downtime.StartedAt).TotalSeconds, 1));
    }
}