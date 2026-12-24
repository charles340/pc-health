using System.Windows;
using System.Windows.Controls;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI.Pages;

public partial class ChecksPage : UserControl
{
    /// <summary>
    /// Under this page width the two buttons beside the headline would leave
    /// it a column only a few letters wide, so they move below it.
    /// </summary>
    private const double ButtonsBesideTextFrom = 720;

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

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool beside = e.NewSize.Width >= ButtonsBesideTextFrom;
        Grid.SetRow(Actions, beside ? 0 : 1);
        Grid.SetColumn(Actions, beside ? 2 : 1);
        Actions.Margin = beside ? default : new Thickness(0, 14, 0, 0);
    }
}
