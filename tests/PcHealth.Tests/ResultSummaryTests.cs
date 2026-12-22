using PcHealth.Core;

namespace PcHealth.Tests;

public sealed class ResultSummaryTests
{
    private static CheckResult[] Mix(int problems = 0, int warnings = 0, int notChecked = 0, int ok = 0) =>
    [
        .. Enumerable.Repeat(Results.With("p", CheckStatus.Problem), problems),
        .. Enumerable.Repeat(Results.With("w", CheckStatus.Warning), warnings),
        .. Enumerable.Repeat(Results.With("u", CheckStatus.CouldNotCheck), notChecked),
        .. Enumerable.Repeat(Results.With("o", CheckStatus.Ok), ok),
    ];

    [Fact]
    public void All_ok_looks_healthy()
    {
        var summary = ResultSummary.Of(Mix(ok: 6));
        Assert.Equal(CheckStatus.Ok, summary.Status);
        Assert.Equal("This PC looks healthy", summary.Headline);
        Assert.Equal("6 OK", summary.Counts);
    }

    [Fact]
    public void One_problem_outweighs_everything_else()
    {
        var summary = ResultSummary.Of(Mix(problems: 1, warnings: 2, notChecked: 1, ok: 2));
        Assert.Equal(CheckStatus.Problem, summary.Status);
        Assert.Equal("This PC needs attention", summary.Headline);
        Assert.Equal("1 problem, 2 warnings, 1 couldn't be checked, 2 OK", summary.Counts);
    }

    [Fact]
    public void Warnings_without_problems_ask_for_a_look()
    {
        var summary = ResultSummary.Of(Mix(warnings: 1, ok: 5));
        Assert.Equal(CheckStatus.Warning, summary.Status);
        Assert.Equal("1 warning, 5 OK", summary.Counts);
    }

    [Fact]
    public void A_check_that_could_not_run_is_not_called_healthy()
    {
        var summary = ResultSummary.Of(Mix(notChecked: 1, ok: 5));
        Assert.Equal(CheckStatus.CouldNotCheck, summary.Status);
        Assert.Contains("not everything could be checked", summary.Headline);
    }

    [Fact]
    public void Sorting_puts_problems_first_and_keeps_the_order_within_a_status()
    {
        CheckResult[] results =
        [
            Results.With("ok 1", CheckStatus.Ok),
            Results.With("warning", CheckStatus.Warning),
            Results.With("not checked", CheckStatus.CouldNotCheck),
            Results.With("ok 2", CheckStatus.Ok),
            Results.With("problem", CheckStatus.Problem),
        ];

        var sorted = ResultOrder.Sort(results);

        Assert.Equal(["problem", "warning", "not checked", "ok 1", "ok 2"], sorted.Select(r => r.Name));
    }
}
