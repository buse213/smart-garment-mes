namespace Mes.Core.Entities;

public class Downtime
{
    public int Id { get; set; }
    public OperationType Station { get; set; }
    public DowntimeReason Reason { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }

    // Set when the maintenance team was notified, so each stop is sent only once.
    public DateTime? AlertedAt { get; set; }
}