namespace SedentaryBreakTracker.App.Models;

public class DailySummary
{
    public int PlannedWorkMinutes { get; set; }
    public int CompletedWorkMinutes { get; set; }
    public int PlannedEllipticalMinutes { get; set; }
    public int CompletedEllipticalMinutes { get; set; }
    public int CompletedCycles { get; set; }
    public double CompliancePercentage { get; set; }
    public int EstimatedCaloriesBurned { get; set; }
}
