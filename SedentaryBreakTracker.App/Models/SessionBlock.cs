namespace SedentaryBreakTracker.App.Models;

public class SessionBlock
{
    public int CycleNumber { get; set; }
    public BlockType Type { get; set; }
    public TimeSpan PlannedDuration { get; set; }
    public TimeSpan ActualDuration { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public BlockStatus Status { get; set; }
    public bool ConfirmedByUser { get; set; }
    public string? Notes { get; set; }
}
