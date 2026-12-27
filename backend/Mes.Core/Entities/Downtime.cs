namespace Mes.Core.Entities;

public class Downtime
{
    public int Id { get; set; }
    public OperationType Station { get; set; }
    public DowntimeReason Reason { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
}