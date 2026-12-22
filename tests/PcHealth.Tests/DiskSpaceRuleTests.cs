using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class DiskSpaceRuleTests
{
    private const long Gb = 1024L * 1024 * 1024;

    private static DriveReading Drive(string name, int freePercent, long totalGb = 200) =>
        new(name, totalGb * Gb, totalGb * Gb * freePercent / 100);

    [Theory]
    [InlineData(25, CheckStatus.Ok)]
    [InlineData(20, CheckStatus.Ok)]
    [InlineData(19, CheckStatus.Warning)]
    [InlineData(10, CheckStatus.Warning)]
    [InlineData(9, CheckStatus.Problem)]
    [InlineData(0, CheckStatus.Problem)]
    public void Status_follows_the_free_percent(int freePercent, CheckStatus expected)
    {
        var result = DiskSpaceRule.Judge([Drive("C:", freePercent)]);
        Assert.Equal(expected, result.Status);
    }

    [Fact]
    public void Free_percent_is_rounded_down_before_it_is_judged()
    {
        // 19.9% free must not show as 20% next to a warning.
        var drive = new DriveReading("C:", 1000 * Gb, 199 * Gb);
        Assert.Equal(19, drive.FreePercent);
        Assert.Equal(CheckStatus.Warning, DiskSpaceRule.Judge([drive]).Status);
    }

    [Fact]
    public void Value_shows_the_drive_the_percent_and_the_sizes()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 8, totalGb: 250)]);
        Assert.Equal("C: 8% free (20 GB of 250 GB)", result.Value);
    }

    [Fact]
    public void The_fullest_disk_decides_the_result()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("D:", 5), Drive("E:", 15)]);
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.StartsWith("D: 5% free", result.Value);
        Assert.Contains("D:", result.Advice);
    }

    [Fact]
    public void Several_disks_are_listed_in_the_details()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("D:", 30)]);
        Assert.Equal(2, result.Details.Count);
        Assert.StartsWith("C: 60% free", result.Details[0]);
        Assert.StartsWith("D: 30% free", result.Details[1]);
    }

    [Fact]
    public void One_disk_needs_no_details()
    {
        Assert.Empty(DiskSpaceRule.Judge([Drive("C:", 60)]).Details);
    }

    [Fact]
    public void Healthy_disks_need_no_action()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60)]);
        Assert.Equal("Nothing to do.", result.Advice);
    }

    [Fact]
    public void No_disks_means_the_check_could_not_run()
    {
        var result = DiskSpaceRule.Judge([]);
        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.Equal("Couldn't check", result.Value);
    }

    [Fact]
    public void A_disk_that_reports_no_size_counts_as_full()
    {
        Assert.Equal(0, new DriveReading("C:", 0, 0).FreePercent);
    }
}
