using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Reports;
using PcHealth.Core.Rules;
using PcHealth.Core.Samples;

namespace PcHealth.Tests;

public sealed class SamplePcTests
{
    // The samples wait a moment for the progress bar's sake. Tests don't need to.
    private static async Task<IReadOnlyList<CheckResult>> Check(SamplePc pc) =>
        await new CheckRunner(pc with { NetworkDelay = TimeSpan.Zero }).RunAsync();

    private static CheckStatus StatusOf(IReadOnlyList<CheckResult> results, string name) =>
        Assert.Single(results, r => r.Name == name).Status;

    [Fact]
    public async Task The_healthy_pc_passes_every_check()
    {
        var results = await Check(SamplePcs.Healthy);
        Assert.Equal(HealthChecks.All.Count, results.Count);
        Assert.All(results, result => Assert.Equal(CheckStatus.Ok, result.Status));
    }

    [Fact]
    public async Task The_full_disk_pc_has_a_disk_space_problem_first()
    {
        var results = await Check(SamplePcs.FullDisk);
        Assert.Equal(DiskSpaceRule.Name, results[0].Name);
        Assert.Equal(CheckStatus.Problem, results[0].Status);
        Assert.StartsWith("C: 3% free", results[0].Value);
        Assert.Equal(CheckStatus.Warning, StatusOf(results, MemoryRule.Name));
        Assert.Equal(CheckStatus.Warning, StatusOf(results, UptimeRule.Name));
        Assert.Equal(CheckStatus.Warning, StatusOf(results, SystemEventsRule.Name));
    }

    [Fact]
    public async Task The_no_internet_pc_has_no_connection()
    {
        var results = await Check(SamplePcs.NoInternet);
        var network = Assert.Single(results, r => r.Name == NetworkRule.Name);
        Assert.Equal(CheckStatus.Problem, network.Status);
        Assert.Equal("No connection", network.Value);
        Assert.Equal(CheckStatus.CouldNotCheck, StatusOf(results, SystemEventsRule.Name));
    }

    [Fact]
    public async Task Together_the_samples_show_every_kind_of_result()
    {
        var seen = new HashSet<CheckStatus>();
        foreach (var pc in SamplePcs.All)
            seen.UnionWith((await Check(pc)).Select(r => r.Status));

        Assert.Equal(Enum.GetValues<CheckStatus>().ToHashSet(), seen);
    }

    [Fact]
    public async Task Sample_events_carry_recent_times()
    {
        var ago = TimeSpan.FromDays(2) + TimeSpan.FromHours(4);
        string before = Format.Moment(DateTime.Now - ago);

        var results = await Check(SamplePcs.FullDisk);

        string after = Format.Moment(DateTime.Now - ago);
        string detail = Assert.Single(Assert.Single(results, r => r.Name == SystemEventsRule.Name).Details);
        // The minute can tick over while the checks run.
        Assert.Contains(detail, new[] { $"Kernel-Power, event 41, {before}", $"Kernel-Power, event 41, {after}" });
    }

    [Fact]
    public async Task A_test_mode_report_says_so_at_the_top_of_both_formats()
    {
        var pc = SamplePcs.FullDisk;
        var report = new HealthReport(new DateTime(2026, 12, 23, 14, 5, 0), pc.ReadWindowsVersion(), await Check(pc), "1.0.0")
        {
            SamplePcName = pc.Name,
        };
        const string note = "TEST MODE. These results are made up. They show a PC with a full disk, not a real one.";

        string text = TextReport.Build(report);
        string html = HtmlReport.Build(report);

        Assert.Equal(note, text.Split("\r\n")[1]);
        Assert.Contains($"<p class=\"test\">{note}</p>", html);
        Assert.Contains("<title>PC health report (test mode)", html);
        Assert.True(html.IndexOf(note, StringComparison.Ordinal) < html.IndexOf("<section", StringComparison.Ordinal));
    }

    [Fact]
    public void A_report_of_a_real_pc_has_no_test_mode_label()
    {
        var report = new HealthReport(DateTime.Now, "Windows 11 Pro", [], "1.0.0");
        Assert.Null(report.TestModeNote);
        Assert.DoesNotContain("TEST MODE", TextReport.Build(report));
        Assert.DoesNotContain("TEST MODE", HtmlReport.Build(report));
        Assert.DoesNotContain("class=\"test\"", HtmlReport.Build(report));
    }

    [Fact]
    public async Task The_text_shows_every_value_and_detail_the_saved_file_holds()
    {
        foreach (var pc in SamplePcs.All)
        {
            var results = await Check(pc);
            var report = new HealthReport(DateTime.Now, pc.ReadWindowsVersion(), results, "1.0.0") { SamplePcName = pc.Name };
            string text = TextReport.Build(report);

            foreach (var result in results)
            {
                Assert.Contains(result.Value, text);
                Assert.All(result.Details, detail => Assert.Contains("- " + detail, text));
            }
        }
    }

    [Fact]
    public async Task Every_sample_report_fits_a_deskline_ticket()
    {
        foreach (var pc in SamplePcs.All)
        {
            var report = new HealthReport(DateTime.Now, pc.ReadWindowsVersion(), await Check(pc), "1.0.0") { SamplePcName = pc.Name };
            Assert.True(TextReport.Build(report).Length <= TextReport.TicketLimit, pc.Name);
        }
    }
}
