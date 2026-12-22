using System.Windows;
using PcHealth.UI.ViewModels;

namespace PcHealth.UI;

public partial class MainWindow : Window
{
    internal MainWindow(MainViewModel model)
    {
        InitializeComponent();
        DataContext = model;
    }
}
