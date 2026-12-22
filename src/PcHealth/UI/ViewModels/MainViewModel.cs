using System.Collections.ObjectModel;
using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;

namespace PcHealth.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IPcReader _pc;
    private bool _isChecking;

    public MainViewModel(IPcReader pc)
    {
        _pc = pc;
    }

    public ObservableCollection<CheckResult> Results { get; } = [];

    public bool IsChecking
    {
        get => _isChecking;
        private set
        {
            if (SetField(ref _isChecking, value))
                OnPropertyChanged(nameof(CanCheck));
        }
    }

    public bool CanCheck => !IsChecking;

    /// <summary>
    /// Runs the checks on background threads. The await gives the window's
    /// thread back until they finish, so the window keeps responding.
    /// </summary>
    public async Task CheckAsync()
    {
        if (IsChecking)
            return;

        IsChecking = true;
        try
        {
            Results.Clear();
            foreach (var result in await new CheckRunner(_pc).RunAsync())
                Results.Add(result);
        }
        finally
        {
            IsChecking = false;
        }
    }
}
