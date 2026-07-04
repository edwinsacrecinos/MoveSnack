using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SedentaryBreakTracker.App;

public partial class MessagePromptWindow : Window
{
    public MessagePromptWindow(
        string title,
        string message,
        string primaryButtonText,
        string? secondaryButtonText,
        string? imagePath)
    {
        InitializeComponent();
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;
        PrimaryButton.Content = primaryButtonText;

        if (string.IsNullOrWhiteSpace(secondaryButtonText))
        {
            SecondaryButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            SecondaryButton.Content = secondaryButtonText;
        }

        ApplyImage(imagePath);
    }

    private void ApplyImage(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            ImagePanel.Background = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#FFFFD9EC"),
                (Color)ColorConverter.ConvertFromString("#FFE3F7FF"),
                45);
            return;
        }

        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();

        ImagePanel.Background = new ImageBrush(bitmap)
        {
            Stretch = Stretch.UniformToFill,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center
        };
    }

    private void PrimaryClicked(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void SecondaryClicked(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
