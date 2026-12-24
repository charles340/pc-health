using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class NetworkRuleTests
{
    private static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(23);

    [Fact]
    public void A_working_connection_is_ok_and_shows_the_lookup_time()
    {
        var result = NetworkRule.Judge(new NetworkReading(true, true, Fast));
        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.Equal("Connected (name lookup took 23 ms)", result.Value);
    }

    [Fact]
    public void Nothing_reached_and_nothing_looked_up_is_no_connection()
    {
        var result = NetworkRule.Judge(new NetworkReading(false, false, TimeSpan.FromSeconds(3)));
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.Equal("No connection", result.Value);
        Assert.Contains("Wi-Fi", result.Advice);
    }

    [Fact]
    public void A_connection_without_dns_is_a_problem()
    {
        var result = NetworkRule.Judge(new NetworkReading(true, false, TimeSpan.FromSeconds(3)));
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.Contains("DNS", result.Explanation);
    }

    [Fact]
    public void Dns_without_an_answer_from_the_test_servers_is_only_a_warning()
    {
        // Office networks often block ping, so this alone doesn't prove the PC is offline.
        var result = NetworkRule.Judge(new NetworkReading(false, true, Fast));
        Assert.Equal(CheckStatus.Warning, result.Status);
    }

    [Theory]
    [InlineData(1000, CheckStatus.Ok)]
    [InlineData(1001, CheckStatus.Warning)]
    [InlineData(2500, CheckStatus.Warning)]
    public void A_lookup_over_one_second_is_slow(int milliseconds, CheckStatus expected)
    {
        var result = NetworkRule.Judge(new NetworkReading(true, true, TimeSpan.FromMilliseconds(milliseconds)));
        Assert.Equal(expected, result.Status);
    }

    [Fact]
    public void A_slow_lookup_shows_its_time_in_seconds()
    {
        var result = NetworkRule.Judge(new NetworkReading(true, true, TimeSpan.FromMilliseconds(1800)));
        Assert.Equal("DNS lookup is slow (1.8 seconds)", result.Value);
    }

    [Fact]
    public void A_lookup_just_over_one_second_does_not_show_as_one_second()
    {
        var result = NetworkRule.Judge(new NetworkReading(true, true, TimeSpan.FromMilliseconds(1040)));
        Assert.Equal(CheckStatus.Warning, result.Status);
        Assert.Equal("DNS lookup is slow (1.1 seconds)", result.Value);
    }

    [Fact]
    public void A_lookup_of_exactly_one_second_is_written_in_the_singular()
    {
        var result = NetworkRule.Judge(new NetworkReading(true, true, TimeSpan.FromSeconds(1)));
        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.Equal("Connected (name lookup took 1 second)", result.Value);
    }
}
