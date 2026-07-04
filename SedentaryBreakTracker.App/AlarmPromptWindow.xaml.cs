using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SedentaryBreakTracker.App;

public partial class AlarmPromptWindow : Window
{
    private readonly DispatcherTimer _moveTimer;
    private double _baseLeft;
    private double _baseTop;
    private double _vibrationStep;
    private bool _allowClose;

    public AlarmPromptWindow(string? imagePath)
    {
        InitializeComponent();
        Loaded += OnLoaded;
        ApplyBackground(imagePath);

        _moveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(35)
        };
        _moveTimer.Tick += OnMoveTick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _baseLeft = SystemParameters.WorkArea.Left + ((SystemParameters.WorkArea.Width - Width) / 2);
        _baseTop = SystemParameters.WorkArea.Top + ((SystemParameters.WorkArea.Height - Height) / 2);
        Left = _baseLeft;
        Top = _baseTop;
        Activate();
        Topmost = true;
        _moveTimer.Start();
    }

    private void OnMoveTick(object? sender, EventArgs e)
    {
        _vibrationStep += 0.35;
        Left = _baseLeft + Math.Sin(_vibrationStep) * 6;
        Top = _baseTop + Math.Cos(_vibrationStep * 1.3) * 3;
    }

    private void ApplyBackground(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            ImageOverlay.Background = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#FFFAD4E8"),
                (Color)ColorConverter.ConvertFromString("#FFFFF1B8"),
                35);
            return;
        }

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();

        ImageOverlay.Background = new ImageBrush(bitmap)
        {
            Stretch = Stretch.UniformToFill,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center
        };
    }

    private void StartClicked(object sender, RoutedEventArgs e)
    {
        _allowClose = true;
        _moveTimer.Stop();
        DialogResult = true;
        Close();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Activate();
            Topmost = true;
            return;
        }

        base.OnClosing(e);
    }
}
