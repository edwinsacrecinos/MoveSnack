using System.IO;
using System.Media;
using System.Windows.Media;

namespace SedentaryBreakTracker.App.Services;

public interface ISoundService
{
    void PlayWorkFinished();
    void PlayExerciseFinished();
    void StartWorkAlarmLoop();
    void StartFinalAlarmLoop();
    void StartExerciseClockLoop();
    void StopExerciseClock();
    void StopAlarm();
}

public class SoundService : ISoundService
{
    private readonly string _baseDirectory = AppContext.BaseDirectory;
    private MediaPlayer? _alarmPlayer;
    private MediaPlayer? _exerciseClockPlayer;
    private bool _loopAlarm;
    private bool _loopExerciseClock;

    public void PlayWorkFinished()
    {
        PlayOrFallback("work_finished.wav", SystemSounds.Asterisk);
    }

    public void PlayExerciseFinished()
    {
        PlayOrFallback("exercise_finished.wav", SystemSounds.Exclamation);
    }

    public void StartWorkAlarmLoop()
    {
        StartAlarmLoop(Path.Combine(_baseDirectory, "multi", "naruto_ringtone.mp3"), SystemSounds.Hand);
    }

    public void StartFinalAlarmLoop()
    {
        StartAlarmLoop(Path.Combine(_baseDirectory, "multi", "finalizar", "finalAlarma.mp3"), SystemSounds.Exclamation);
    }

    public void StartExerciseClockLoop()
    {
        StopExerciseClock();
        StartExerciseLoop(Path.Combine(_baseDirectory, "multi", "contador.mp3"));
    }

    public void StopExerciseClock()
    {
        _loopExerciseClock = false;
        if (_exerciseClockPlayer is null)
        {
            return;
        }

        _exerciseClockPlayer.MediaEnded -= OnExerciseClockMediaEnded;
        _exerciseClockPlayer.Stop();
        _exerciseClockPlayer.Close();
        _exerciseClockPlayer = null;
    }

    public void StopAlarm()
    {
        _loopAlarm = false;
        if (_alarmPlayer is null)
        {
            return;
        }

        _alarmPlayer.MediaEnded -= OnAlarmMediaEnded;
        _alarmPlayer.Stop();
        _alarmPlayer.Close();
        _alarmPlayer = null;
    }

    private void PlayOrFallback(string fileName, SystemSound fallback)
    {
        var path = Path.Combine(_baseDirectory, "Assets", "Sounds", fileName);
        if (!File.Exists(path))
        {
            fallback.Play();
            return;
        }

        try
        {
            using var player = new SoundPlayer(path);
            player.Play();
        }
        catch
        {
            fallback.Play();
        }
    }

    private void OnAlarmMediaEnded(object? sender, EventArgs e)
    {
        if (!_loopAlarm || _alarmPlayer is null)
        {
            return;
        }

        _alarmPlayer.Position = TimeSpan.Zero;
        _alarmPlayer.Play();
    }

    private void OnExerciseClockMediaEnded(object? sender, EventArgs e)
    {
        if (!_loopExerciseClock || _exerciseClockPlayer is null)
        {
            return;
        }

        _exerciseClockPlayer.Position = TimeSpan.Zero;
        _exerciseClockPlayer.Play();
    }

    private void StartAlarmLoop(string audioPath, SystemSound fallback)
    {
        StopAlarm();

        if (!File.Exists(audioPath))
        {
            fallback.Play();
            return;
        }

        _alarmPlayer = new MediaPlayer
        {
            Volume = 1.0
        };
        _loopAlarm = true;
        _alarmPlayer.MediaEnded += OnAlarmMediaEnded;
        _alarmPlayer.Open(new Uri(audioPath, UriKind.Absolute));
        _alarmPlayer.Play();
    }

    private void StartExerciseLoop(string audioPath)
    {
        if (!File.Exists(audioPath))
        {
            return;
        }

        _exerciseClockPlayer = new MediaPlayer
        {
            Volume = 0.75
        };
        _loopExerciseClock = true;
        _exerciseClockPlayer.MediaEnded += OnExerciseClockMediaEnded;
        _exerciseClockPlayer.Open(new Uri(audioPath, UriKind.Absolute));
        _exerciseClockPlayer.Play();
    }
}
