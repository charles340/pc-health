using System.Windows;
using System.Windows.Controls;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI.Pages;

public partial class ChecksPage : UserControl
{
    public ChecksPage()
    {
        InitializeComponent();
    }

    /// <summary>Raised when the user asks for the report of the results on screen.</summary>
    public event EventHandler? ReportRequested;

    private async void OnCheck(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
            await model.CheckAsync();
    }

    private void OnReport(object sender, RoutedEventArgs e) => ReportRequested?.Invoke(this, EventArgs.Empty);
}
