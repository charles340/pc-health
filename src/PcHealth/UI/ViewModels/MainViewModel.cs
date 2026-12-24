using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;
using PcHealth.Core.Reports;
using PcHealth.Core.Samples;
using PcHealth.Core.Settings;

namespace PcHealth.UI.ViewModels;

/// <summary>An entry in the test mode list. Sample is null for "Off".</summary>
public sealed record TestModeChoice(string Label, SamplePc? Sample)
{
    /// <summary>The list shows this text, and screen readers read it.</summary>
    public override string ToString() => Label;
}

public sealed class MainViewModel : ObservableObject
{
    private static readonly string AppVersion =
        typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    private readonly IPcReader _thisPc;
    private readonly SettingsStore _store;
    private readonly AppSettings _settings;
    private TestModeChoice _testMode;
    private bool _isChecking;
    private int _checksDone;
    private int _checksTotal = HealthChecks.All.Count;
    private ResultSummary? _summary;
    private string _headline = "";
    private string _subline = "";
    private HealthReport? _report;
    private string _reportText = "";
    private string _reportStatus = "";
    private string? _savedReportPath;
    private string _settingsStatus;

    /// <param name="settings">What <paramref name="store"/> loaded.</param>
    public MainViewModel(IPcReader thisPc, SettingsStore store, AppSettings settings)
    {
        _thisPc = thisPc;
        _store = store;
        _settings = settings;
        _settingsStatus = store.LoadError ?? "";

        var modes = new List<TestModeChoice> { new("Off", null) };
        modes.AddRange(SamplePcs.All.Select(pc => new TestModeChoice(char.ToUpperInvariant(pc.Name[0]) + pc.Name[1..], pc)));
        TestModes = modes;
        _testMode = modes[0];
        ShowInvitation();
    }

    public string AppTitle => $"PC Health {AppVersion}";

    // ---- Settings ----

    public bool CheckOnStart
    {
        get => _settings.CheckOnStart;
        set
        {
            if (_settings.CheckOnStart == value)
                return;
            _settings.CheckOnStart = value;
            SettingsStatus = _store.Save(_settings)
                ? ""
                : "This setting couldn't be saved. It applies until the app is closed, and then goes back to what it was.";
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Empty while the settings file does what the page says. Otherwise it
    /// says what went wrong: the file couldn't be read when the app started,
    /// or the last change couldn't be written to it.
    /// </summary>
    public string SettingsStatus
    {
        get => _settingsStatus;
        private set => SetField(ref _settingsStatus, value);
    }

    // ---- Test mode ----

    public IReadOnlyList<TestModeChoice> TestModes { get; }

    /// <summary>
    /// Which PC the checks look at: this one, or a made-up one. Changing it
    /// clears the results, so results of one PC are never shown under the
    /// label of another.
    /// </summary>
    public TestModeChoice TestMode
    {
        get => _testMode;
        set
        {
            // The list hands over null for a moment while it rebuilds.
            if (value is null || IsChecking || !SetField(ref _testMode, value))
                return;
            OnPropertyChanged(nameof(IsTestMode));
            OnPropertyChanged(nameof(TestModeNotice));
            OnPropertyChanged(nameof(ModeText));
            OnPropertyChanged(nameof(WindowTitle));
            OnPropertyChanged(nameof(CheckButtonText));
            Results.Clear();
            Summary = null;
            Report = null;
            ShowInvitation();
        }
    }

    public bool IsTestMode => _testMode.Sample is not null;

    /// <summary>The banner above the results and above the report while test mode is on.</summary>
    public string TestModeNotice => _testMode.Sample is { } sample
        ? $"Test mode is on. The results are made up and show {sample.Name}. Turn it off under Settings to check this PC."
        : "";

    /// <summary>The line at the bottom of the navigation list.</summary>
    public string ModeText => IsTestMode ? "Test mode: made-up results" : "Checks this PC";

    public string WindowTitle => IsTestMode ? "PC Health (test mode)" : "PC Health";

    public string CheckButtonText => IsTestMode ? "Check the made-up PC" : "Check this PC";

    // ---- Checks ----

    /// <summary>The results on screen, problems first.</summary>
    public ObservableCollection<ResultViewModel> Results { get; } = [];

    public bool IsChecking
    {
        get => _isChecking;
        private set
        {
            if (!SetField(ref _isChecking, value))
                return;
            OnPropertyChanged(nameof(CanCheck));
            OnPropertyChanged(nameof(NoReportTitle));
            OnPropertyChanged(nameof(NoReportText));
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

        // Test mode swaps the reader and nothing else: the same checks and
        // rules run against the made-up readings.
        var sample = _testMode.Sample;
        IPcReader pc = sample is null ? _thisPc : sample;
        var runner = new CheckRunner(pc);

        IsChecking = true;
        Summary = null;
        Report = null;
        Results.Clear();
        ChecksDone = 0;
        ChecksTotal = runner.CheckCount;
        Headline = sample is null ? "Checking this PC..." : "Checking the made-up PC...";
        Subline = ProgressText();
        try
        {
            // Progress<T> remembers the thread it was created on (the
            // window's) and calls back there, so touching Results is safe.
            var checkNames = runner.CheckNames;
            var progress = new Progress<CheckResult>(result =>
            {
                Insert(result, checkNames);
                ChecksDone++;
                Subline = ProgressText();
            });

            var results = await runner.RunAsync(progress);
            string windows = await Task.Run(pc.ReadWindowsVersion);

            Show(results);
            Summary = ResultSummary.Of(results);
            Report = new HealthReport(DateTime.Now, windows, results, AppVersion) { SamplePcName = sample?.Name };
            Headline = Summary.Headline;
            Subline = $"{Summary.Counts}. Checked at {Report.CreatedAt.ToString("HH:mm", CultureInfo.InvariantCulture)}.";
        }
        catch (Exception)
        {
            // The runner turns a failed check into a result, so this is not
            // expected. If it happens anyway, say so and leave the window usable.
            Results.Clear();
            Headline = "The check didn't finish";
            Subline = "Something went wrong while checking. Press the button to try again.";
        }
        finally
        {
            IsChecking = false;
        }
    }

    // ---- Report ----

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

    /// <summary>
    /// What the report page says while there is no report. That is before
    /// the first run, and also during every run, because a run starts by
    /// clearing the old report.
    /// </summary>
    public string NoReportTitle => IsChecking ? "The check is still running" : "No results yet";

    public string NoReportText => IsChecking
        ? "The report appears here as soon as the check has finished."
        : "The report is made from the results of a health check. Run one first.";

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
    public string SuggestedReportFileName
    {
        get
        {
            if (Report is null)
                return "PC health report.html";
            string label = Report.SamplePcName is null ? "" : " (test mode)";
            string date = Report.CreatedAt.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
            return $"PC health report{label} {date}.html";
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

    /// <summary>
    /// For when the saved file couldn't be opened or shown. The links to it
    /// go away, so they can't be pressed a second time with nothing happening.
    /// </summary>
    public void SavedReportGone()
    {
        SavedReportPath = null;
        ReportStatus = "The saved file couldn't be opened. It may have been moved or deleted. Save the report again.";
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

    // ---- Helpers ----

    /// <summary>The text of the summary card before a run.</summary>
    private void ShowInvitation()
    {
        int count = HealthChecks.All.Count;
        if (_testMode.Sample is { } sample)
        {
            Headline = "Try the checks on a made-up PC";
            Subline = $"Test mode shows {sample.Name}. Nothing on this PC is read.";
        }
        else
        {
            Headline = "Check this PC's health";
            Subline = $"{count} checks that take a few seconds. The app only reads information. It never changes or repairs anything.";
        }
    }

    private string ProgressText() => $"Checked {ChecksDone} of {ChecksTotal}";

    /// <summary>
    /// Puts a result that just came in at the place it will have in the
    /// final list, so the cards already on screen stay as they are.
    /// </summary>
    private void Insert(CheckResult result, IReadOnlyList<string> checkNames)
    {
        var shown = Results.Select(r => r.Result).ToArray();
        Results.Insert(ResultOrder.IndexFor(shown, result, checkNames), new ResultViewModel(result));
    }

    /// <summary>
    /// Makes the list match the final results. It does already when every
    /// result was inserted as it came in, and then the cards are left alone,
    /// which keeps a card open that the user opened during the run.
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
