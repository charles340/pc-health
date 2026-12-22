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
        DataContext = model;
        _checks.ReportRequested += (_, _) => NavReport.IsChecked = true;
        _report.ChecksRequested += (_, _) => NavChecks.IsChecked = true;
        NavChecks.IsChecked = true;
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
