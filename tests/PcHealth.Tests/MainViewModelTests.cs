using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;
using PcHealth.Core.Settings;
using PcHealth.UI.ViewModels;

namespace PcHealth.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private const long Gb = 1024L * 1024 * 1024;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "PcHealthTests-" + Guid.NewGuid().ToString("N"));

    public MainViewModelTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    private MainViewModel Model(IPcReader? pc = null) =>
        new(pc ?? new FakePc(), new SettingsStore(Path.Combine(_folder, "settings.json")), new AppSettings());

    private static TestModeChoice Choice(MainViewModel model, string label) =>
        Assert.Single(model.TestModes, mode => mode.Label == label);

    [Fact]
    public void Before_the_first_run_there_are_no_results_and_no_report()
    {
        var model = Model();

        Assert.Empty(model.Results);
        Assert.False(model.HasReport);
        Assert.False(model.HasSummary);
        Assert.Equal("Check this PC's health", model.Headline);
        Assert.Equal("Check this PC", model.CheckButtonText);
        Assert.Equal("PC Health", model.WindowTitle);
    }

    [Fact]
    public void A_run_shows_every_result_once_with_the_problems_first()
    {
        // The disk is the first check declared and the restart the third.
        // Both are problems here, and memory is a warning between them.
        var pc = new FakePc
        {
            Drives = () => [new DriveReading("C:", 500 * Gb, 20 * Gb, IsWindowsDrive: true)],
            Memory = () => new MemoryReading(16 * Gb, 2 * Gb),
            Uptime = () => TimeSpan.FromDays(45),
        };
        var model = Model(pc);

        UiThread.Run(model.CheckAsync);

        Assert.Equal(
            [DiskSpaceRule.Name, UptimeRule.Name, MemoryRule.Name, NetworkRule.Name, SystemEventsRule.Name, DiskHealthRule.Name],
            model.Results.Select(result => result.Name));
        Assert.Equal(HealthChecks.All.Count, model.ChecksDone);
        Assert.False(model.IsChecking);
        Assert.Equal("This PC needs attention", model.Headline);
        Assert.StartsWith("2 problems, 1 warning, 3 OK. Checked at ", model.Subline);
    }

    [Fact]
    public void A_run_leaves_a_report_of_the_same_results()
    {
        var model = Model();

        UiThread.Run(model.CheckAsync);

        Assert.True(model.HasReport);
        Assert.Equal(model.Results.Select(result => result.Result), model.Report!.Results);
        Assert.Null(model.Report.SamplePcName);
        Assert.StartsWith("PC health report\r\nCreated: ", model.ReportText);
    }

    [Fact]
    public void While_a_check_runs_the_report_page_says_so_and_does_not_ask_for_a_run()
    {
        var model = Model();
        Assert.Equal("No results yet", model.NoReportTitle);
        Assert.Contains("Run one first.", model.NoReportText);

        string? titleDuringTheRun = null;
        string? textDuringTheRun = null;
        var changed = new List<string?>();
        model.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        UiThread.Run(async () =>
        {
            var run = model.CheckAsync();
            Assert.True(model.IsChecking);
            Assert.False(model.HasReport);
            titleDuringTheRun = model.NoReportTitle;
            textDuringTheRun = model.NoReportText;
            await run;
        });

        Assert.Equal("The check is still running", titleDuringTheRun);
        Assert.Equal("The report appears here as soon as the check has finished.", textDuringTheRun);
        Assert.Contains(nameof(MainViewModel.NoReportTitle), changed);
        Assert.Contains(nameof(MainViewModel.NoReportText), changed);
        Assert.Equal("No results yet", model.NoReportTitle);
    }

    [Fact]
    public void A_card_that_needs_action_starts_open_and_one_that_is_ok_starts_closed()
    {
        var model = Model(new FakePc { Uptime = () => TimeSpan.FromDays(45) });

        UiThread.Run(model.CheckAsync);

        Assert.True(model.Results.Single(result => result.Name == UptimeRule.Name).IsExpanded);
        Assert.False(model.Results.Single(result => result.Name == MemoryRule.Name).IsExpanded);
    }

    [Fact]
    public void Test_mode_checks_the_made_up_pc_and_labels_everything()
    {
        var model = Model();

        model.TestMode = Choice(model, "A PC with no internet");
        UiThread.Run(model.CheckAsync);

        Assert.True(model.IsTestMode);
        Assert.Equal("PC Health (test mode)", model.WindowTitle);
        Assert.Equal("Check the made-up PC", model.CheckButtonText);
        Assert.Contains("a PC with no internet", model.TestModeNotice);
        Assert.Equal("a PC with no internet", model.Report!.SamplePcName);
        Assert.Contains("TEST MODE", model.ReportText);
        Assert.Equal("No connection", model.Results.Single(result => result.Name == NetworkRule.Name).Value);
    }

    [Fact]
    public void Switching_test_mode_clears_the_results_of_the_other_pc()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);
        Assert.NotEmpty(model.Results);

        model.TestMode = Choice(model, "A healthy PC");

        Assert.Empty(model.Results);
        Assert.False(model.HasReport);
        Assert.False(model.HasSummary);
        Assert.Equal("", model.ReportText);
        Assert.Equal("Try the checks on a made-up PC", model.Headline);
    }

    [Fact]
    public void Turning_on_check_on_start_writes_the_settings_file()
    {
        var store = new SettingsStore(Path.Combine(_folder, "settings.json"));
        var model = new MainViewModel(new FakePc(), store, store.Load());

        model.CheckOnStart = true;

        Assert.True(store.Load().CheckOnStart);
        Assert.Equal("", model.SettingsStatus);
    }

    [Fact]
    public void A_setting_that_cannot_be_saved_is_reported()
    {
        // A file where the settings folder should be, so the folder can't be made.
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "");
        var store = new SettingsStore(Path.Combine(blocker, "settings.json"));
        var model = new MainViewModel(new FakePc(), store, store.Load());

        model.CheckOnStart = true;

        Assert.True(model.CheckOnStart);
        Assert.Contains("couldn't be saved", model.SettingsStatus);
    }

    [Fact]
    public void A_settings_file_that_could_not_be_read_is_mentioned_on_the_settings_page()
    {
        string file = Path.Combine(_folder, "settings.json");
        File.WriteAllText(file, "{ this is not json");
        var store = new SettingsStore(file);

        var model = new MainViewModel(new FakePc(), store, store.Load());

        Assert.Equal("The settings file couldn't be read, so the defaults are used.", model.SettingsStatus);
        Assert.False(model.CheckOnStart);
    }

    [Fact]
    public void Test_mode_is_off_when_the_app_starts()
    {
        var model = Model();
        Assert.False(model.IsTestMode);
        Assert.Equal("Off", model.TestMode.Label);
    }

    [Fact]
    public void The_suggested_file_name_has_the_date_and_says_when_the_results_are_made_up()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);
        Assert.Matches(@"^PC health report \d{4}-\d{2}-\d{2} \d{4}\.html$", model.SuggestedReportFileName);

        model.TestMode = Choice(model, "A healthy PC");
        UiThread.Run(model.CheckAsync);
        Assert.Matches(@"^PC health report \(test mode\) \d{4}-\d{2}-\d{2} \d{4}\.html$", model.SuggestedReportFileName);
    }

    [Fact]
    public void Saving_writes_the_html_report_and_says_where()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);
        string file = Path.Combine(_folder, "report.html");

        model.SaveReport(file);

        Assert.StartsWith("<!DOCTYPE html>", File.ReadAllText(file));
        Assert.Equal("Saved as report.html.", model.ReportStatus);
        Assert.True(model.HasSavedReport);
    }

    [Fact]
    public void A_report_that_cannot_be_saved_says_so_and_offers_no_file_to_open()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);

        model.SaveReport(Path.Combine(_folder, "no such folder", "report.html"));

        Assert.Equal("The report couldn't be saved there. Try another folder, such as Documents.", model.ReportStatus);
        Assert.False(model.HasSavedReport);
    }

    [Fact]
    public void A_saved_file_that_has_gone_is_reported_and_its_links_go_away()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);
        model.SaveReport(Path.Combine(_folder, "report.html"));

        model.SavedReportGone();

        Assert.False(model.HasSavedReport);
        Assert.Equal("The saved file couldn't be opened. It may have been moved or deleted. Save the report again.", model.ReportStatus);
    }

    [Fact]
    public void A_new_run_forgets_the_file_saved_from_the_last_one()
    {
        var model = Model();
        UiThread.Run(model.CheckAsync);
        model.SaveReport(Path.Combine(_folder, "report.html"));

        UiThread.Run(model.CheckAsync);

        Assert.False(model.HasSavedReport);
        Assert.Equal("", model.ReportStatus);
    }
}
