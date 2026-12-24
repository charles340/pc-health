using System.Windows;
using PcHealth.UI.Pages;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI;

public partial class MainWindow : Window
{
    private readonly ChecksPage _checks = new();
    private readonly ReportPage _report = new();
    private readonly SettingsPage _settings = new();

    internal MainWindow(MainViewModel model)
    {
        InitializeComponent();
        FitToScreen();
        DataContext = model;
        _checks.ReportRequested += (_, _) => NavReport.IsChecked = true;
        _report.ChecksRequested += (_, _) => NavChecks.IsChecked = true;
        NavChecks.IsChecked = true;
    }

    /// <summary>
    /// Shrinks the window to the space the screen has. The usual size is
    /// taller than a small laptop screen, or a larger one scaled to 150%,
    /// and WPF would then open the window with its title bar above the top
    /// of the screen, where the mouse can't reach it to move or close it.
    /// </summary>
    private void FitToScreen()
    {
        // The screen without the taskbar, in the same units as Width and Height.
        var screen = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, screen.Width);
        MinHeight = Math.Min(MinHeight, screen.Height);
        Width = Math.Min(Width, screen.Width);
        Height = Math.Min(Height, screen.Height);
    }

    private void OnNavigate(object sender, RoutedEventArgs e)
    {
        PageHost.Content = sender switch
        {
            _ when sender == NavReport => _report,
            _ when sender == NavSettings => _settings,
            _ => _checks,
        };
    }
}
