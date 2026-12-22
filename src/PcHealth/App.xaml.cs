using System.Windows;
using PcHealth.Core.Windows;
using PcHealth.UI;
using PcHealth.UI.ViewModels;

namespace PcHealth;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var model = new MainViewModel(new WindowsPcReader());
        new MainWindow(model).Show();
    }
}
