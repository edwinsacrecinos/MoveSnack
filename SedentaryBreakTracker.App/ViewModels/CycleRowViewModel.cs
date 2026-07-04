using System.ComponentModel;
using System.Runtime.CompilerServices;
using SedentaryBreakTracker.App.Models;

namespace SedentaryBreakTracker.App.ViewModels;

public class CycleRowViewModel : INotifyPropertyChanged
{
    private string _workDisplay = "55 min · Pendiente";
    private string _ellipticalDisplay = "5 min · Pendiente";
    private string _state = "Pendiente";
    private string _cycleStart = "-";
    private string _cycleEnd = "-";

    public int CycleNumber { get; set; }

    public string WorkDisplay
    {
        get => _workDisplay;
        set
        {
            _workDisplay = value;
            OnPropertyChanged();
        }
    }

    public string EllipticalDisplay
    {
        get => _ellipticalDisplay;
        set
        {
            _ellipticalDisplay = value;
            OnPropertyChanged();
        }
    }

    public string State
    {
        get => _state;
        set
        {
            _state = value;
            OnPropertyChanged();
        }
    }

    public string CycleStart
    {
        get => _cycleStart;
        set
        {
            _cycleStart = value;
            OnPropertyChanged();
        }
    }

    public string CycleEnd
    {
        get => _cycleEnd;
        set
        {
            _cycleEnd = value;
            OnPropertyChanged();
        }
    }

    public void Update(SessionBlock? work, SessionBlock? elliptical, int workMinutes, int ellipticalMinutes)
    {
        WorkDisplay = $"{workMinutes} min · {ToLabel(work)}";
        EllipticalDisplay = $"{ellipticalMinutes} min · {ToLabel(elliptical)}";
        CycleStart = FormatTime(work?.StartedAt);
        CycleEnd = FormatTime(elliptical?.FinishedAt ?? work?.FinishedAt);

        State = work?.ConfirmedByUser == true && elliptical?.ConfirmedByUser == true
            ? "Completado"
            : work?.Status == BlockStatus.Active || elliptical?.Status == BlockStatus.Active
                ? "En progreso"
                : work?.Status == BlockStatus.AwaitingConfirmation || elliptical?.Status == BlockStatus.AwaitingConfirmation
                    ? "Confirmar"
                    : work?.Status == BlockStatus.Paused || elliptical?.Status == BlockStatus.Paused
                        ? "Pausado"
                        : "Pendiente";
    }

    private static string ToLabel(SessionBlock? block)
    {
        if (block is null)
        {
            return "Pendiente";
        }

        return block.Status switch
        {
            BlockStatus.Active => "Activa",
            BlockStatus.AwaitingConfirmation => "Confirmar",
            BlockStatus.Completed => "Completa",
            BlockStatus.Paused => "Pausada",
            BlockStatus.Skipped => "Omitida",
            _ => "Pendiente"
        };
    }

    private static string FormatTime(DateTime? value) => value?.ToString("HH:mm") ?? "-";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
