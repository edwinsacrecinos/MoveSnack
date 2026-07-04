using System.Windows;

namespace SedentaryBreakTracker.App;

public partial class OptionsWindow : Window
{
    public OptionsWindow(bool exerciseClockEnabled)
    {
        InitializeComponent();
        EnabledCheckBox.IsChecked = exerciseClockEnabled;
        DisabledCheckBox.IsChecked = !exerciseClockEnabled;
    }

    public bool ExerciseClockEnabled => EnabledCheckBox.IsChecked == true;

    private void SaveClicked(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelClicked(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void EnabledCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        DisabledCheckBox.IsChecked = false;
    }

    private void EnabledCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        if (DisabledCheckBox.IsChecked != true)
        {
            EnabledCheckBox.IsChecked = true;
        }
    }

    private void DisabledCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        EnabledCheckBox.IsChecked = false;
    }

    private void DisabledCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        if (EnabledCheckBox.IsChecked != true)
        {
            DisabledCheckBox.IsChecked = true;
        }
    }
}
