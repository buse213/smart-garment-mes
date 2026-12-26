using Mes.Api.Contracts;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api")]
public class BundlesController(MesDbContext db) : ControllerBase
{
    [HttpGet("work-orders/{workOrderId:int}/bundles")]
    public async Task<ActionResult<List<BundleResponse>>> GetByWorkOrder(int workOrderId)
    {
        var bundles = await db.Bundles
            .AsNoTracking()
            .Include(x => x.WorkOrder).ThenInclude(x => x.Operations)
            .Where(x => x.WorkOrderId == workOrderId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        return bundles.Select(ToResponse).ToList();
    }

    [HttpPost("work-orders/{workOrderId:int}/bundles")]
    public async Task<ActionResult<List<BundleResponse>>> Create(
        int workOrderId, CreateBundlesRequest request)
    {
        var order = await db.WorkOrders
            .Include(x => x.Operations)
            .FirstOrDefaultAsync(x => x.Id == workOrderId);

        if (order is null)
        {
            return NotFound();
        }

        if (await db.Bundles.AnyAsync(x => x.WorkOrderId == workOrderId))
        {
            return Conflict(new { message = "Bundles already exist for this work order." });
        }

        var bundles = new List<Bundle>();
        var remaining = order.Quantity;

        while (remaining > 0)
        {
            var quantity = Math.Min(request.BundleSize, remaining);
            bundles.Add(new Bundle
            {
                WorkOrder = order,
                Code = $"{order.OrderNo}-B{bundles.Count + 1:D2}",
                Quantity = quantity
            });
            remaining -= quantity;
        }

        db.Bundles.AddRange(bundles);
        await db.SaveChangesAsync();

        return bundles.Select(ToResponse).ToList();
    }

    [HttpGet("bundles/{code}/qr")]
    public async Task<IActionResult> GetQr(string code)
    {
        if (!await db.Bundles.AnyAsync(x => x.Code == code))
        {
            return NotFound();
        }

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(code, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);

        return File(qrCode.GetGraphic(10), "image/png");
    }

    [HttpPost("bundles/{code}/scan")]
    public async Task<ActionResult<BundleResponse>> Scan(string code, ScanRequest request)
    {
        if (!Enum.TryParse<OperationType>(request.Operation, true, out var operation))
        {
            return BadRequest(new { message = "Unknown operation." });
        }

        var bundle = await db.Bundles
            .Include(x => x.WorkOrder).ThenInclude(x => x.Operations)
            .FirstOrDefaultAsync(x => x.Code == code);

        if (bundle is null)
        {
            return NotFound();
        }

        if (bundle.WorkOrder.Status == WorkOrderStatus.Cancelled)
        {
            return Conflict(new { message = "Work order is cancelled." });
        }

        var next = GetNextOperation(bundle);

        if (next is null)
        {
            return Conflict(new { message = "Bundle is already finished." });
        }

        if (next.Type != operation)
        {
            return Conflict(new { message = $"Wrong station. Next operation is {next.Type}." });
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        db.BundleScans.Add(new BundleScan
        {
            BundleId = bundle.Id,
            WorkOrderOperationId = next.Id
        });
        bundle.LastCompletedSequence = next.Sequence;
        await db.SaveChangesAsync();

        var quantity = bundle.Quantity;
        await db.WorkOrderOperations
            .Where(x => x.Id == next.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(
                x => x.CompletedQuantity, x => x.CompletedQuantity + quantity));

        var orderId = bundle.WorkOrderId;
        var orderQuantity = bundle.WorkOrder.Quantity;
        var hasOpenWork = await db.WorkOrderOperations
            .AnyAsync(x => x.WorkOrderId == orderId && x.CompletedQuantity < orderQuantity);

        bundle.WorkOrder.Status = hasOpenWork
            ? WorkOrderStatus.InProgress
            : WorkOrderStatus.Completed;
        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return ToResponse(bundle);
    }

    private static WorkOrderOperation? GetNextOperation(Bundle bundle) =>
        bundle.WorkOrder.Operations
            .OrderBy(x => x.Sequence)
            .FirstOrDefault(x => x.Sequence > bundle.LastCompletedSequence);

    private static BundleResponse ToResponse(Bundle bundle) => new(
        bundle.Code, bundle.Quantity, bundle.LastCompletedSequence,
        GetNextOperation(bundle)?.Type.ToString());
}