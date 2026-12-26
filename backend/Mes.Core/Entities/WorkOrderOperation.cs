namespace Mes.Core.Entities;

public class WorkOrderOperation
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;

    public int Sequence { get; set; }
    public OperationType Type { get; set; }
    public decimal StandardMinutes { get; set; }
    public int CompletedQuantity { get; set; }
}