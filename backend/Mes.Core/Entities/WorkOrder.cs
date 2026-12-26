namespace Mes.Core.Entities;

public class WorkOrder
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Planned;
    public DateTime DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<WorkOrderOperation> Operations { get; set; } = [];
}