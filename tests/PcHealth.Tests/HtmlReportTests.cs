using PcHealth.Core;
using PcHealth.Core.Reports;

namespace PcHealth.Tests;

public sealed class HtmlReportTests
{
    private static readonly CheckResult FullDisk =
        new("Free disk space", CheckStatus.Problem, "C: 6% free (15 GB of 237 GB)", "A disk is almost full.", "Free up space on C: today.")
        {
            Details = ["C: 6% free (15 GB of 237 GB)", "D: 40% free (380 GB of 931 GB)"],
        };

    private static readonly CheckResult MemoryOk =
        new("Memory in use", CheckStatus.Ok, "70% in use (11 GB of 16 GB)", "Enough memory.", "Nothing to do.");

    private static HealthReport Report(params CheckResult[] results) => new(
        new DateTime(2026, 12, 23, 14, 5, 0),
        "Windows 11 Pro, version 25H2 (build 26200.7462)",
        results,
        "1.0.0");

    [Fact]
    public void The_page_has_the_date_the_windows_version_and_the_summary()
    {
        string html = HtmlReport.Build(Report(FullDisk, MemoryOk));
        Assert.Contains("2026-12-23 14:05", html);
        Assert.Contains("Windows 11 Pro, version 25H2 (build 26200.7462)", html);
        Assert.Contains("This PC needs attention (1 problem, 1 OK)", html);
    }

    [Fact]
    public void Every_result_has_its_value_explanation_advice_and_details()
    {
        string html = HtmlReport.Build(Report(FullDisk, MemoryOk));
        Assert.Contains("<span class=\"badge\">Problem</span>Free disk space", html);
        Assert.Contains("A disk is almost full.", html);
        Assert.Contains("Free up space on C: today.", html);
        Assert.Contains("<li>D: 40% free (380 GB of 931 GB)</li>", html);
        Assert.Contains("<span class=\"badge\">OK</span>Memory in use", html);
        Assert.Contains("Nothing to do.", html);
    }

    [Fact]
    public void Text_from_the_pc_cannot_add_markup_to_the_page()
    {
        var odd = MemoryOk with { Name = "<script>alert(1)</script>", Value = "\"quoted\" & <b>bold</b>" };

        string html = HtmlReport.Build(Report(odd));

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<b>bold</b>", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
    }

    [Fact]
    public void The_page_is_one_file_with_nothing_to_download()
    {
        string html = HtmlReport.Build(Report(FullDisk, MemoryOk));
        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<link", html);
        Assert.DoesNotContain("<img", html);
        Assert.DoesNotContain("http", html);
    }

    [Fact]
    public void On_paper_the_status_words_are_dark_text_and_not_white_on_a_colour()
    {
        string html = HtmlReport.Build(Report(FullDisk, MemoryOk));

        // Browsers print without background colours unless told otherwise.
        string printRules = html[html.IndexOf("@media print", StringComparison.Ordinal)..html.IndexOf("</style>", StringComparison.Ordinal)];
        Assert.Contains(".problem .badge, .warning .badge, .ok .badge, .unknown .badge", printRules);
        Assert.Contains("color: #1b1b1b", printRules);
        Assert.Contains("border: 1px solid #1b1b1b", printRules);
    }

    [Fact]
    public void The_page_says_what_was_left_out()
    {
        Assert.Contains(HealthReport.LeftOutNote, HtmlReport.Build(Report(MemoryOk)));
    }

    [Fact]
    public void A_check_that_could_not_run_gets_its_own_style_and_reason()
    {
        var failed = CheckResult.CouldNotCheck("Disk health", "This version of Windows doesn't report disk health.");

        string html = HtmlReport.Build(Report(failed));

        Assert.Contains("<section class=\"unknown\">", html);
        Assert.Contains("Couldn&#39;t check", html);
        Assert.Contains("This version of Windows doesn&#39;t report disk health.", html);
    }
}
