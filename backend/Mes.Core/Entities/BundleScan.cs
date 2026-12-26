namespace Mes.Core.Entities;

public class BundleScan
{
    public int Id { get; set; }
    public int BundleId { get; set; }
    public Bundle Bundle { get; set; } = null!;

    public int WorkOrderOperationId { get; set; }
    public WorkOrderOperation WorkOrderOperation { get; set; } = null!;

    public DateTime ScannedAt { get; set; } = DateTime.UtcNow;
}