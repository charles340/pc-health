using PcHealth.Core;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class UptimeRuleTests
{
    [Theory]
    [InlineData(0, 3, CheckStatus.Ok)]
    [InlineData(7, 0, CheckStatus.Ok)]
    [InlineData(7, 1, CheckStatus.Warning)]
    [InlineData(30, 0, CheckStatus.Warning)]
    [InlineData(30, 1, CheckStatus.Problem)]
    [InlineData(200, 0, CheckStatus.Problem)]
    public void Status_follows_the_time_since_the_last_restart(int days, int hours, CheckStatus expected)
    {
        var result = UptimeRule.Judge(new TimeSpan(days, hours, 0, 0));
        Assert.Equal(expected, result.Status);
    }

    [Theory]
    [InlineData(7, "7 days", CheckStatus.Ok)]
    [InlineData(30, "30 days", CheckStatus.Warning)]
    public void Minutes_are_not_shown_so_they_are_not_judged(int days, string shown, CheckStatus expected)
    {
        // "7 days" next to a warning for over 7 days would look wrong.
        var result = UptimeRule.Judge(new TimeSpan(days, 0, 59, 59));
        Assert.Equal(shown, result.Value);
        Assert.Equal(expected, result.Status);
    }

    [Theory]
    [InlineData(12, 4, 30, "12 days, 4 hours")]
    [InlineData(1, 1, 0, "1 day, 1 hour")]
    [InlineData(7, 0, 59, "7 days")]
    [InlineData(0, 5, 59, "5 hours")]
    [InlineData(0, 0, 12, "12 minutes")]
    [InlineData(0, 0, 1, "1 minute")]
    [InlineData(0, 0, 0, "0 minutes")]
    public void Value_is_written_in_days_hours_or_minutes(int days, int hours, int minutes, string expected)
    {
        Assert.Equal(expected, UptimeRule.Judge(new TimeSpan(days, hours, minutes, 0)).Value);
    }

    [Fact]
    public void A_long_time_without_a_restart_advises_restart_over_shut_down()
    {
        var result = UptimeRule.Judge(TimeSpan.FromDays(9));
        Assert.Contains("Choose Restart", result.Advice);
    }
}
