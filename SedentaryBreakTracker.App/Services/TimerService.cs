using System.Windows.Threading;

namespace SedentaryBreakTracker.App.Services;

public interface ITimerService
{
    event EventHandler<TimeSpan>? Tick;
    event EventHandler? Completed;
    TimeSpan Remaining { get; }
    bool IsRunning { get; }
    void Start(TimeSpan duration);
    void Pause();
    void Resume();
    void Stop();
}

public class TimerService : ITimerService
{
    private readonly DispatcherTimer _timer;

    public TimerService()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += OnTick;
    }

    public event EventHandler<TimeSpan>? Tick;
    public event EventHandler? Completed;

    public TimeSpan Remaining { get; private set; } = TimeSpan.Zero;
    public bool IsRunning => _timer.IsEnabled;

    public void Start(TimeSpan duration)
    {
        Remaining = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        Tick?.Invoke(this, Remaining);

        if (Remaining == TimeSpan.Zero)
        {
            Completed?.Invoke(this, EventArgs.Empty);
            return;
        }

        _timer.Start();
    }

    public void Pause()
    {
        _timer.Stop();
    }

    public void Resume()
    {
        if (Remaining > TimeSpan.Zero)
        {
            _timer.Start();
        }
    }

    public void Stop()
    {
        _timer.Stop();
        Remaining = TimeSpan.Zero;
        Tick?.Invoke(this, Remaining);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (Remaining > TimeSpan.Zero)
        {
            Remaining = Remaining.Subtract(TimeSpan.FromSeconds(1));
            Tick?.Invoke(this, Remaining);
        }

        if (Remaining <= TimeSpan.Zero)
        {
            _timer.Stop();
            Remaining = TimeSpan.Zero;
            Tick?.Invoke(this, Remaining);
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }
}
