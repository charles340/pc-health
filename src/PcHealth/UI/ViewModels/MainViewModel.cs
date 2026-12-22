using System.Collections.ObjectModel;
using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IPcReader _pc;

    public MainViewModel(IPcReader pc)
    {
        _pc = pc;
    }

    public ObservableCollection<CheckResult> Results { get; } = [];

    public void Check()
    {
        Results.Clear();
        Results.Add(DiskSpaceRule.Judge(_pc.ReadDrives()));
        Results.Add(MemoryRule.Judge(_pc.ReadMemory()));
        Results.Add(UptimeRule.Judge(_pc.ReadUptime()));
    }
}
