namespace SedentaryBreakTracker.App.Models;

public class AppSettings
{
    public int WorkMinutes { get; set; } = 55;
    public int EllipticalMinutes { get; set; } = 5;
    public int Cycles { get; set; } = 9;
    public bool SoundEnabled { get; set; } = true;
    public bool ExerciseClockSoundEnabled { get; set; } = true;
    public bool AutoStartNextBlock { get; set; } = true;
    public string ExportFolder { get; set; } = string.Empty;
}
