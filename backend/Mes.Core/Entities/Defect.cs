namespace Mes.Core.Entities;

public class Defect
{
    public int Id { get; set; }
    public int BundleId { get; set; }
    public Bundle Bundle { get; set; } = null!;

    public DefectType Type { get; set; }
    public int Quantity { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}