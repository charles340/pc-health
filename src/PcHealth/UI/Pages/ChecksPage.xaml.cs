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

    private void OnCheck(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
            model.Check();
    }
}
