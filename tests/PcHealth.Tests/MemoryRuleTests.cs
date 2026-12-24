using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class MemoryRuleTests
{
    private const long Gb = 1024L * 1024 * 1024;

    private static MemoryReading Used(int percent) => new(100 * Gb, (100 - percent) * Gb);

    [Theory]
    [InlineData(50, CheckStatus.Ok)]
    [InlineData(80, CheckStatus.Ok)]
    [InlineData(81, CheckStatus.Warning)]
    [InlineData(90, CheckStatus.Warning)]
    [InlineData(91, CheckStatus.Problem)]
    [InlineData(100, CheckStatus.Problem)]
    public void Status_follows_the_percent_in_use(int usedPercent, CheckStatus expected)
    {
        Assert.Equal(expected, MemoryRule.Judge(Used(usedPercent)).Status);
    }

    [Theory]
    [InlineData(800, 80, CheckStatus.Ok)]
    [InlineData(801, 81, CheckStatus.Warning)]
    [InlineData(900, 90, CheckStatus.Warning)]
    [InlineData(904, 91, CheckStatus.Problem)]
    [InlineData(999, 100, CheckStatus.Problem)]
    public void Percent_in_use_is_rounded_up_before_it_is_judged(int usedTenths, int shownPercent, CheckStatus expected)
    {
        // 90.4% in use is over 90, so it must not show as 90% next to a warning.
        var memory = new MemoryReading(1000 * Gb, (1000 - usedTenths) * Gb);
        Assert.Equal(shownPercent, memory.UsedPercent);
        Assert.Equal(expected, MemoryRule.Judge(memory).Status);
    }

    [Fact]
    public void Value_shows_the_percent_and_the_sizes()
    {
        var result = MemoryRule.Judge(new MemoryReading(16 * Gb, 6 * Gb));
        Assert.Equal("63% in use (10 GB of 16 GB)", result.Value);
    }

    [Fact]
    public void No_memory_reported_means_the_check_could_not_run()
    {
        Assert.Equal(CheckStatus.CouldNotCheck, MemoryRule.Judge(new MemoryReading(0, 0)).Status);
    }

    [Fact]
    public void More_free_than_total_counts_as_nothing_in_use()
    {
        Assert.Equal(0, new MemoryReading(8 * Gb, 9 * Gb).UsedPercent);
    }
}
