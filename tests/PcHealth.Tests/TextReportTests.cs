using PcHealth.Core;
using PcHealth.Core.Reports;

namespace PcHealth.Tests;

public sealed class TextReportTests
{
    private static readonly CheckResult FullDisk =
        new("Free disk space", CheckStatus.Problem, "C: 6% free (15 GB of 237 GB)", "A disk is almost full.", "Free up space on C: today.")
        {
            Details = ["C: 6% free (15 GB of 237 GB)", "D: 40% free (380 GB of 931 GB)"],
        };

    private static readonly CheckResult MemoryOk =
        new("Memory in use", CheckStatus.Ok, "70% in use (11 GB of 16 GB)", "Enough memory.", "Nothing to do.");

    private static readonly CheckResult UptimeOk =
        new("Time since last restart", CheckStatus.Ok, "1 hour", "Restarted lately.", "Nothing to do.");

    private static HealthReport Report(params CheckResult[] results) => new(
        new DateTime(2026, 12, 23, 14, 5, 0),
        "Windows 11 Pro, version 25H2 (build 26200.7462)",
        results,
        "1.0.0");

    [Fact]
    public void The_report_reads_like_this()
    {
        string expected = string.Join("\r\n",
            "PC health report",
            "Created: 2026-12-23 14:05",
            "Windows: Windows 11 Pro, version 25H2 (build 26200.7462)",
            "Result: This PC needs attention (1 problem, 2 OK)",
            "",
            "[PROBLEM] Free disk space: C: 6% free (15 GB of 237 GB)",
            "What it means: A disk is almost full.",
            "What to do: Free up space on C: today.",
            "- C: 6% free (15 GB of 237 GB)",
            "- D: 40% free (380 GB of 931 GB)",
            "",
            "[OK] Memory in use: 70% in use (11 GB of 16 GB)",
            "[OK] Time since last restart: 1 hour",
            "",
            "This report leaves out user names, file names, IP addresses and the name of the PC.",
            "Made with PC Health 1.0.0");

        Assert.Equal(expected, TextReport.Build(Report(FullDisk, MemoryOk, UptimeOk)));
    }

    [Fact]
    public void A_result_that_is_ok_keeps_its_detail_lines()
    {
        // The saved HTML report lists these lines, and the text is the
        // preview of it, so the text can't leave them out.
        var disks = new CheckResult("Disk health", CheckStatus.Ok, "All 2 disks are healthy", "No faults.", "Nothing to do.")
        {
            Details = ["Contoso SSD 256GB: healthy", "Fabrikam HDD 1TB: healthy"],
        };

        string text = TextReport.Build(Report(MemoryOk, disks, UptimeOk));

        Assert.Contains(string.Join("\r\n",
            "[OK] Memory in use: 70% in use (11 GB of 16 GB)",
            "[OK] Disk health: All 2 disks are healthy",
            "- Contoso SSD 256GB: healthy",
            "- Fabrikam HDD 1TB: healthy",
            "[OK] Time since last restart: 1 hour"), text);
        Assert.DoesNotContain("No faults.", text);
    }

    [Fact]
    public void Every_result_is_in_the_report()
    {
        string text = TextReport.Build(Report(FullDisk, MemoryOk, UptimeOk));
        Assert.Contains("Free disk space", text);
        Assert.Contains("Memory in use", text);
        Assert.Contains("Time since last restart", text);
    }

    [Fact]
    public void A_check_that_could_not_run_gives_its_reason()
    {
        var failed = CheckResult.CouldNotCheck("Disk health", "Windows refused access to the disk health information.");
        string text = TextReport.Build(Report(failed));
        Assert.Contains("[COULDN'T CHECK] Disk health", text);
        Assert.Contains("Windows refused access", text);
    }

    [Fact]
    public void A_normal_report_fits_a_deskline_ticket_with_room_to_spare()
    {
        string text = TextReport.Build(Report(FullDisk, MemoryOk, UptimeOk));
        Assert.True(text.Length < TextReport.TicketLimit / 2, $"The report is {text.Length} characters long.");
    }

    [Fact]
    public void Details_are_dropped_first_when_the_report_is_too_long()
    {
        var noisy = FullDisk with { Details = Enumerable.Range(0, 400).Select(i => $"Detail line number {i}").ToArray() };

        string text = TextReport.Build(Report(noisy, MemoryOk));

        Assert.True(text.Length <= TextReport.TicketLimit);
        Assert.DoesNotContain("Detail line number", text);
        Assert.Contains("What to do: Free up space on C: today.", text);
        Assert.Contains("[OK] Memory in use", text);
        Assert.Contains("[The detail lines are left out to fit. The saved HTML report has them.]", text);
    }

    [Fact]
    public void A_report_that_fits_has_no_note_about_left_out_details()
    {
        Assert.DoesNotContain("left out to fit", TextReport.Build(Report(FullDisk, MemoryOk, UptimeOk)));
    }

    [Fact]
    public void The_report_never_goes_over_the_limit()
    {
        var endless = FullDisk with { Explanation = new string('x', 20_000) };

        string text = TextReport.Build(Report(endless, MemoryOk));

        Assert.Equal(TextReport.TicketLimit, text.Length);
        Assert.EndsWith("[Shortened to fit. Save the HTML report for the rest.]", text);
    }

    [Fact]
    public void A_smaller_limit_can_be_asked_for()
    {
        string text = TextReport.Build(Report(FullDisk, MemoryOk, UptimeOk), maxLength: 200);
        Assert.True(text.Length <= 200);
    }
}
