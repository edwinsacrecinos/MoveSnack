using System.IO;
using System.Windows;
using System.Windows.Media;

namespace SedentaryBreakTracker.App.Services;

public interface IAlarmPromptService
{
    bool ShowWorkFinishedPrompt();
    bool ShowEllipticalFinishedPrompt();
    bool ShowFinishDayConfirmation();
    void ShowSessionCompletedMessage(string sessionStartText, string sessionEndText, string reportPath);
}

public class AlarmPromptService : IAlarmPromptService
{
    private readonly ISoundService _soundService;
    private readonly Random _random = new();

    public AlarmPromptService(ISoundService soundService)
    {
        _soundService = soundService;
    }

    public bool ShowWorkFinishedPrompt()
    {
        return ShowPrompt(
            () => new AlarmPromptWindow(GetRandomBackgroundPath(Path.Combine("multi", "finalizar"), "final*.png")),
            () => _soundService.StartWorkAlarmLoop());
    }

    public bool ShowEllipticalFinishedPrompt()
    {
        return ShowPrompt(
            () => new FinishPromptWindow(GetRandomBackgroundPath(Path.Combine("multi", "finalizar"), "final*.png")),
            () => _soundService.StartFinalAlarmLoop());
    }

    public bool ShowFinishDayConfirmation()
    {
        BringAppToFront();
        var window = new MessagePromptWindow(
            "Finalizar jornada",
            "¿Deseas finalizar la jornada y generar el registro del día?",
            "Sí",
            "No",
            GetRandomBackgroundPath(Path.Combine("multi", "finalizar"), "final*.png"));

        AttachOwner(window);
        return window.ShowDialog() == true;
    }

    public void ShowSessionCompletedMessage(string sessionStartText, string sessionEndText, string reportPath)
    {
        BringAppToFront();
        var window = new MessagePromptWindow(
            "Jornada finalizada",
            $"Inicio: {sessionStartText}\nFin: {sessionEndText}\n\nReporte generado en:\n{reportPath}",
            "Aceptar",
            null,
            GetRandomBackgroundPath(Path.Combine("multi", "finalizar"), "final*.png"));

        AttachOwner(window);
        window.ShowDialog();
    }

    private bool ShowPrompt(Func<Window> createWindow, Action startAlarm)
    {
        BringAppToFront();
        startAlarm();

        try
        {
            var window = createWindow();
            AttachOwner(window);

            var result = window.ShowDialog();
            return result == true;
        }
        finally
        {
            _soundService.StopAlarm();
            BringAppToFront();
        }
    }

    private string? GetRandomBackgroundPath(string relativeFolder, string pattern)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, relativeFolder);
        if (!Directory.Exists(folder))
        {
            return null;
        }

        var files = Directory.GetFiles(folder, pattern);
        if (files.Length == 0)
        {
            return null;
        }

        return files[_random.Next(files.Length)];
    }

    private static void BringAppToFront()
    {
        if (Application.Current?.MainWindow is not Window mainWindow)
        {
            return;
        }

        mainWindow.WindowState = WindowState.Normal;
        mainWindow.ShowInTaskbar = true;
        mainWindow.Activate();
        mainWindow.Topmost = true;
        mainWindow.Topmost = false;
        mainWindow.Focus();
    }

    private static void AttachOwner(Window window)
    {
        if (Application.Current?.MainWindow is Window mainWindow &&
            mainWindow.IsLoaded &&
            mainWindow.IsVisible)
        {
            window.Owner = mainWindow;
        }
    }
}
