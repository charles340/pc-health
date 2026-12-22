using System.Windows;
using PcHealth.Core.Settings;
using PcHealth.Core.Windows;
using PcHealth.UI;
using PcHealth.UI.ViewModels;

namespace PcHealth;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var store = new SettingsStore(SettingsStore.DefaultPath);
        var settings = store.Load();
        var model = new MainViewModel(new WindowsPcReader(), store, settings);
        new MainWindow(model).Show();

        if (settings.CheckOnStart)
            await model.CheckAsync();
    }
}
