using System.Windows;
using SedentaryBreakTracker.App.ViewModels;

namespace SedentaryBreakTracker.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        Closing += OnClosing;
        Loaded += OnLoaded;
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _viewModel.OnWindowClosing();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Normal;
        ShowInTaskbar = true;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OpenOptionsClicked(object sender, RoutedEventArgs e)
    {
        var optionsWindow = new OptionsWindow(_viewModel.ExerciseClockSoundEnabled)
        {
            Owner = this
        };

        if (optionsWindow.ShowDialog() == true)
        {
            _viewModel.ExerciseClockSoundEnabled = optionsWindow.ExerciseClockEnabled;
        }
    }
}
