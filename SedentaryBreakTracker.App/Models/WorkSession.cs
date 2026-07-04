namespace SedentaryBreakTracker.App.Models;

public class WorkSession
{
    public DateOnly Date { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int TotalCyclesPlanned { get; set; } = 9;
    public List<SessionBlock> Blocks { get; set; } = [];
    public string? DailyNotes { get; set; }
    public int CurrentBlockIndex { get; set; }
    public int RemainingBlockSeconds { get; set; }
    public bool IsPaused { get; set; }
    public bool IsFinished { get; set; }
}
