using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class SystemEventsRuleTests
{
    private static readonly DateTime Start = new(2026, 12, 21, 14, 3, 0);

    private static CriticalEvent[] Events(int count) =>
        Enumerable.Range(0, count)
            .Select(i => new CriticalEvent("Kernel-Power", 41, Start.AddHours(-i)))
            .ToArray();

    [Theory]
    [InlineData(0, CheckStatus.Ok)]
    [InlineData(1, CheckStatus.Warning)]
    [InlineData(2, CheckStatus.Warning)]
    [InlineData(3, CheckStatus.Problem)]
    [InlineData(40, CheckStatus.Problem)]
    public void Status_follows_the_number_of_critical_events(int count, CheckStatus expected)
    {
        Assert.Equal(expected, SystemEventsRule.Judge(Events(count)).Status);
    }

    [Theory]
    [InlineData(0, "No critical events in the last 7 days")]
    [InlineData(1, "1 critical event in the last 7 days")]
    [InlineData(4, "4 critical events in the last 7 days")]
    public void Value_counts_the_events(int count, string expected)
    {
        Assert.Equal(expected, SystemEventsRule.Judge(Events(count)).Value);
    }

    [Fact]
    public void One_event_is_explained_as_a_single_event()
    {
        var result = SystemEventsRule.Judge(Events(1));
        Assert.Contains("a critical event", result.Explanation);
        Assert.Contains("A single event", result.Explanation);
    }

    [Fact]
    public void Two_events_are_not_explained_as_a_single_event()
    {
        var result = SystemEventsRule.Judge(Events(2));
        Assert.StartsWith("Windows recorded 2 critical events this week.", result.Explanation);
        Assert.DoesNotContain("single", result.Explanation);
        Assert.Contains("each time", result.Advice);
    }

    [Fact]
    public void Details_give_the_source_number_and_time_of_each_event()
    {
        var result = SystemEventsRule.Judge([new CriticalEvent("Kernel-Power", 41, Start)]);
        Assert.Equal(["Kernel-Power, event 41, 2026-12-21 14:03"], result.Details);
    }

    [Fact]
    public void Details_list_the_newest_event_first()
    {
        var result = SystemEventsRule.Judge(
        [
            new CriticalEvent("Older", 1, Start.AddDays(-2)),
            new CriticalEvent("Newer", 2, Start),
        ]);
        Assert.StartsWith("Newer", result.Details[0]);
        Assert.StartsWith("Older", result.Details[1]);
    }

    [Fact]
    public void A_long_list_is_cut_off_but_still_counted()
    {
        var result = SystemEventsRule.Judge(Events(14));
        Assert.Equal("14 critical events in the last 7 days", result.Value);
        Assert.Equal(SystemEventsRule.MostListed + 1, result.Details.Count);
        Assert.Equal("and 4 more", result.Details[^1]);
    }

    [Fact]
    public void No_events_means_no_details()
    {
        Assert.Empty(SystemEventsRule.Judge([]).Details);
    }
}
