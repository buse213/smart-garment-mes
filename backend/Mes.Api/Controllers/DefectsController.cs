using Mes.Api.Contracts;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api/bundles/{code}/defects")]
public class DefectsController(MesDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<DefectResponse>> Create(string code, CreateDefectRequest request)
    {
        if (!Enum.TryParse<DefectType>(request.Type, true, out var type) || !Enum.IsDefined(type))
        {
            return BadRequest(new { message = "Unknown defect type." });
        }

        var bundle = await db.Bundles
            .AsNoTracking()
            .Include(x => x.WorkOrder.Operations)
            .FirstOrDefaultAsync(x => x.Code == code);

        if (bundle is null)
        {
            return NotFound();
        }

        var next = bundle.WorkOrder.Operations
            .OrderBy(x => x.Sequence)
            .FirstOrDefault(x => x.Sequence > bundle.LastCompletedSequence);

        if (next?.Type != OperationType.QualityControl)
        {
            return Conflict(new { message = "Bundle is not at quality control." });
        }

        var recorded = await db.Defects
            .Where(x => x.BundleId == bundle.Id)
            .SumAsync(x => x.Quantity);

        if (recorded + request.Quantity > bundle.Quantity)
        {
            return Conflict(new { message = "Defects cannot exceed the bundle quantity." });
        }

        db.Defects.Add(new Defect
        {
            BundleId = bundle.Id,
            Type = type,
            Quantity = request.Quantity
        });
        await db.SaveChangesAsync();

        return new DefectResponse(
            bundle.Code, type.ToString(), request.Quantity, recorded + request.Quantity);
    }
}