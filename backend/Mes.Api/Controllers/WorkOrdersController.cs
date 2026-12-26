using Mes.Api.Contracts;
using Mes.Core.Entities;
using Mes.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mes.Api.Controllers;

[ApiController]
[Route("api/work-orders")]
public class WorkOrdersController(MesDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<WorkOrderResponse>>> GetAll()
    {
        var orders = await db.WorkOrders
            .AsNoTracking()
            .Include(x => x.Operations)
            .OrderBy(x => x.DueDate)
            .ToListAsync();

        return orders.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkOrderResponse>> GetById(int id)
    {
        var order = await db.WorkOrders
            .AsNoTracking()
            .Include(x => x.Operations)
            .FirstOrDefaultAsync(x => x.Id == id);

        return order is null ? NotFound() : ToResponse(order);
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderResponse>> Create(CreateWorkOrderRequest request)
    {
        if (await db.WorkOrders.AnyAsync(x => x.OrderNo == request.OrderNo))
        {
            return Conflict(new { message = "Order number already exists." });
        }

        var order = new WorkOrder
        {
            OrderNo = request.OrderNo,
            ProductName = request.ProductName,
            Quantity = request.Quantity,
            DueDate = request.DueDate,
            Operations = CreateDefaultOperations()
        };

        db.WorkOrders.Add(order);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(order));
    }

    private static List<WorkOrderOperation> CreateDefaultOperations() =>
    [
        new() { Sequence = 1, Type = OperationType.Cutting, StandardMinutes = 4 },
        new() { Sequence = 2, Type = OperationType.Sewing, StandardMinutes = 25 },
        new() { Sequence = 3, Type = OperationType.Ironing, StandardMinutes = 5 },
        new() { Sequence = 4, Type = OperationType.QualityControl, StandardMinutes = 3 },
        new() { Sequence = 5, Type = OperationType.Packing, StandardMinutes = 2 }
    ];

    private static WorkOrderResponse ToResponse(WorkOrder order) => new(
        order.Id, order.OrderNo, order.ProductName, order.Quantity,
        order.Status.ToString(), order.DueDate,
        order.Operations
            .OrderBy(o => o.Sequence)
            .Select(o => new OperationResponse(
                o.Sequence, o.Type.ToString(), o.StandardMinutes, o.CompletedQuantity))
            .ToList());
}