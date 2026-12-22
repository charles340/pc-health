using System.Collections.ObjectModel;
using System.Globalization;
using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;

namespace PcHealth.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const string ReadOnlyPromise = "The app only reads information. It never changes or repairs anything.";

    private readonly IPcReader _pc;
    private bool _isChecking;
    private int _checksDone;
    private int _checksTotal = HealthChecks.All.Count;
    private ResultSummary? _summary;
    private string _headline = "Check this PC's health";
    private string _subline = $"{HealthChecks.All.Count} checks that take a few seconds. {ReadOnlyPromise}";

    public MainViewModel(IPcReader pc)
    {
        _pc = pc;
    }

    /// <summary>The results on screen, problems first.</summary>
    public ObservableCollection<ResultViewModel> Results { get; } = [];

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

    public int ChecksDone
    {
        get => _checksDone;
        private set => SetField(ref _checksDone, value);
    }

    public int ChecksTotal
    {
        get => _checksTotal;
        private set => SetField(ref _checksTotal, value);
    }

    /// <summary>Null until a run has finished.</summary>
    public ResultSummary? Summary
    {
        get => _summary;
        private set
        {
            if (SetField(ref _summary, value))
                OnPropertyChanged(nameof(HasSummary));
        }
    }

    public bool HasSummary => Summary is not null;

    public string Headline
    {
        get => _headline;
        private set => SetField(ref _headline, value);
    }

    public string Subline
    {
        get => _subline;
        private set => SetField(ref _subline, value);
    }

    /// <summary>
    /// Runs the checks on background threads. The await gives the window's
    /// thread back until they finish, so the window keeps responding. Each
    /// result is shown as soon as its check is done.
    /// </summary>
    public async Task CheckAsync()
    {
        if (IsChecking)
            return;

        var runner = new CheckRunner(_pc);
        IsChecking = true;
        Summary = null;
        Results.Clear();
        ChecksDone = 0;
        ChecksTotal = runner.CheckCount;
        Headline = "Checking this PC...";
        Subline = ProgressText();
        try
        {
            // Progress<T> remembers the thread it was created on (the
            // window's) and calls back there, so touching Results is safe.
            var progress = new Progress<CheckResult>(result =>
            {
                Insert(result);
                ChecksDone++;
                Subline = ProgressText();
            });

            var results = await runner.RunAsync(progress);

            Show(results);
            Summary = ResultSummary.Of(results);
            Headline = Summary.Headline;
            Subline = $"{Summary.Counts}. Checked at {DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture)}.";
        }
        finally
        {
            IsChecking = false;
        }
    }

    private string ProgressText() => $"Checked {ChecksDone} of {ChecksTotal}";

    /// <summary>Puts a result that just came in at its place in the problems-first order.</summary>
    private void Insert(CheckResult result)
    {
        int rank = ResultOrder.Rank(result.Status);
        int index = 0;
        while (index < Results.Count && ResultOrder.Rank(Results[index].Status) <= rank)
            index++;
        Results.Insert(index, new ResultViewModel(result));
    }

    /// <summary>
    /// Makes the list match the final results. It usually does already,
    /// since each result was inserted as it came in.
    /// </summary>
    private void Show(IReadOnlyList<CheckResult> results)
    {
        if (Results.Select(r => r.Result).SequenceEqual(results))
            return;
        Results.Clear();
        foreach (var result in results)
            Results.Add(new ResultViewModel(result));
    }
}
