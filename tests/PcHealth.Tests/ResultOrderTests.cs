using PcHealth.Core;

namespace PcHealth.Tests;

public sealed class ResultOrderTests
{
    // Two pairs share a status, so the order within a status is tested too.
    private static readonly CheckResult[] Declared =
    [
        Results.With("first", CheckStatus.Ok),
        Results.With("second", CheckStatus.Warning),
        Results.With("third", CheckStatus.Ok),
        Results.With("fourth", CheckStatus.Problem),
        Results.With("fifth", CheckStatus.Warning),
    ];

    private static readonly string[] Names = Declared.Select(r => r.Name).ToArray();

    [Fact]
    public void Results_placed_as_they_finish_end_up_in_the_sorted_order_whatever_order_they_finish_in()
    {
        var expected = ResultOrder.Sort(Declared);

        foreach (var finishOrder in Orders(Declared))
        {
            var shown = new List<CheckResult>();
            foreach (var result in finishOrder)
                shown.Insert(ResultOrder.IndexFor(shown, result, Names), result);

            Assert.Equal(expected, shown);
        }
    }

    [Fact]
    public void A_result_with_the_same_status_goes_by_the_declared_order_and_not_by_when_it_finished()
    {
        var shown = new List<CheckResult> { Declared[2] };

        int index = ResultOrder.IndexFor(shown, Declared[0], Names);

        Assert.Equal(0, index);
    }

    [Fact]
    public void A_result_of_an_unknown_check_goes_last_within_its_status()
    {
        var shown = new List<CheckResult> { Declared[1], Declared[4], Declared[0] };

        int index = ResultOrder.IndexFor(shown, Results.With("unknown", CheckStatus.Warning), Names);

        Assert.Equal(2, index);
    }

    /// <summary>Every order the results can finish in.</summary>
    private static IEnumerable<CheckResult[]> Orders(CheckResult[] results)
    {
        if (results.Length <= 1)
        {
            yield return results;
            yield break;
        }

        for (int i = 0; i < results.Length; i++)
        {
            CheckResult[] rest = [.. results[..i], .. results[(i + 1)..]];
            foreach (var order in Orders(rest))
                yield return [results[i], .. order];
        }
    }
}
