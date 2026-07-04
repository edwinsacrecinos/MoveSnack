using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace SedentaryBreakTracker.App;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        window.Activate();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "MoveSnack");
        Directory.CreateDirectory(appFolder);
        var logPath = Path.Combine(appFolder, "startup-error.log");
        File.AppendAllText(
            logPath,
            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");

        MessageBox.Show(
            $"La aplicacion encontro un error al iniciar.\n\nRevisa:\n{logPath}",
            "Move Snack",
            MessageBoxButton.OK,
            MessageBoxImage.Error);

        e.Handled = true;
        Shutdown(-1);
    }
}
