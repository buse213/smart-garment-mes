namespace Mes.Core.Entities;

public class Bundle
{
    public int Id { get; set; }
    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;

    public string Code { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int LastCompletedSequence { get; set; }

    public List<BundleScan> Scans { get; set; } = [];
}