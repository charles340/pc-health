using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;
using PcHealth.Core.Reports;

namespace PcHealth.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const string ReadOnlyPromise = "The app only reads information. It never changes or repairs anything.";

    private static readonly string AppVersion =
        typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    private readonly IPcReader _pc;
    private bool _isChecking;
    private int _checksDone;
    private int _checksTotal = HealthChecks.All.Count;
    private ResultSummary? _summary;
    private string _headline = "Check this PC's health";
    private string _subline = $"{HealthChecks.All.Count} checks that take a few seconds. {ReadOnlyPromise}";
    private HealthReport? _report;
    private string _reportText = "";
    private string _reportStatus = "";
    private string? _savedReportPath;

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

    /// <summary>The report of the last finished run. Null before the first run and while one is going.</summary>
    public HealthReport? Report
    {
        get => _report;
        private set
        {
            if (!SetField(ref _report, value))
                return;
            ReportText = value is null ? "" : TextReport.Build(value);
            ReportStatus = "";
            SavedReportPath = null;
            OnPropertyChanged(nameof(HasReport));
            OnPropertyChanged(nameof(ReportSizeText));
        }
    }

    public bool HasReport => Report is not null;

    /// <summary>The text version, which is also the preview of what a saved report contains.</summary>
    public string ReportText
    {
        get => _reportText;
        private set => SetField(ref _reportText, value);
    }

    public string ReportSizeText => string.Create(CultureInfo.InvariantCulture,
        $"The text is {ReportText.Length:N0} characters long. A Deskline ticket takes up to {TextReport.TicketLimit:N0}.");

    /// <summary>What the last Save or Copy did. Empty when neither has been used.</summary>
    public string ReportStatus
    {
        get => _reportStatus;
        private set => SetField(ref _reportStatus, value);
    }

    public string? SavedReportPath
    {
        get => _savedReportPath;
        private set
        {
            if (SetField(ref _savedReportPath, value))
                OnPropertyChanged(nameof(HasSavedReport));
        }
    }

    public bool HasSavedReport => SavedReportPath is not null;

    /// <summary>A file name with the date in it and nothing that identifies the PC.</summary>
    public string SuggestedReportFileName => Report is null
        ? "PC health report.html"
        : $"PC health report {Report.CreatedAt.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture)}.html";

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
        Report = null;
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
            string windows = await Task.Run(_pc.ReadWindowsVersion);

            Show(results);
            Summary = ResultSummary.Of(results);
            Report = new HealthReport(DateTime.Now, windows, results, AppVersion);
            Headline = Summary.Headline;
            Subline = $"{Summary.Counts}. Checked at {Report.CreatedAt.ToString("HH:mm", CultureInfo.InvariantCulture)}.";
        }
        finally
        {
            IsChecking = false;
        }
    }

    /// <summary>Writes the HTML report to the file the user picked.</summary>
    public void SaveReport(string path)
    {
        if (Report is null)
            return;

        try
        {
            File.WriteAllText(path, HtmlReport.Build(Report), Encoding.UTF8);
            SavedReportPath = path;
            ReportStatus = $"Saved as {Path.GetFileName(path)}.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SavedReportPath = null;
            ReportStatus = "The report couldn't be saved there. Try another folder, such as Documents.";
        }
    }

    public void ReportCopied()
    {
        SavedReportPath = null;
        ReportStatus = "Copied. Paste it into the ticket with Ctrl+V.";
    }

    public void ReportCopyFailed()
    {
        SavedReportPath = null;
        ReportStatus = "Copying didn't work because another program is using the clipboard. Try again.";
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
