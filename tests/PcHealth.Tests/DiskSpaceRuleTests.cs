using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class DiskSpaceRuleTests
{
    private const long Gb = 1024L * 1024 * 1024;

    // C: is the Windows drive in these tests, as on most PCs.
    private static DriveReading Drive(string name, int freePercent, long totalGb = 200) =>
        new(name, totalGb * Gb, totalGb * Gb * freePercent / 100, IsWindowsDrive: name == "C:");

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
    public void Free_size_is_rounded_down_like_the_percent()
    {
        // 99.6 GB of 500 GB is 19% free. "100 GB of 500 GB" would look like 20%.
        var drive = new DriveReading("C:", 500 * Gb, 99 * Gb + 614 * 1024 * 1024, IsWindowsDrive: true);
        var result = DiskSpaceRule.Judge([drive]);
        Assert.Equal("C: 19% free (99 GB of 500 GB)", result.Value);
        Assert.Equal(CheckStatus.Warning, result.Status);
    }

    [Fact]
    public void The_fullest_disk_decides_the_result()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("D:", 5), Drive("E:", 15)]);
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.StartsWith("D: 5% free", result.Value);
        Assert.Contains("D:", result.Advice);
    }

    [Theory]
    [InlineData(5, CheckStatus.Problem)]
    [InlineData(15, CheckStatus.Warning)]
    public void A_full_disk_without_windows_gets_its_own_explanation_and_advice(int freePercent, CheckStatus expected)
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("E:", freePercent)]);

        Assert.Equal(expected, result.Status);
        Assert.Contains("Windows runs from another disk", result.Explanation);
        Assert.Contains("E:", result.Advice);
        // Advice for the Windows drive would send the reader to the wrong place.
        Assert.DoesNotContain("Recycle Bin", result.Advice);
        Assert.DoesNotContain("uninstall", result.Advice);
    }

    [Theory]
    [InlineData(8, 5, CheckStatus.Problem)]
    [InlineData(18, 12, CheckStatus.Warning)]
    public void The_windows_drive_is_named_when_it_shares_the_worst_status(int windowsFree, int otherFree, CheckStatus expected)
    {
        var result = DiskSpaceRule.Judge([Drive("C:", windowsFree), Drive("D:", otherFree)]);

        Assert.Equal(expected, result.Status);
        Assert.StartsWith($"C: {windowsFree}% free", result.Value);
        Assert.Contains("The Windows drive", result.Explanation);
        Assert.Contains("Recycle Bin", result.Advice);
    }

    [Fact]
    public void A_worse_disk_is_named_ahead_of_a_windows_drive_with_a_warning()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 15), Drive("D:", 5)]);
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.StartsWith("D: 5% free", result.Value);
    }

    [Fact]
    public void A_small_disk_without_windows_is_left_out_and_listed_as_not_counted()
    {
        // A recovery partition is small and almost full on every PC that has one.
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("R:", 5, totalGb: 20)]);

        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.StartsWith("C: 60% free", result.Value);
        Assert.Contains("smaller than 32 GB", result.Explanation);
        Assert.Equal("C: 60% free (120 GB of 200 GB)", result.Details[0]);
        Assert.Equal("R: 5% free (1 GB of 20 GB), not counted because it is smaller than 32 GB", result.Details[1]);
    }

    [Theory]
    [InlineData(31, CheckStatus.Ok)]
    [InlineData(32, CheckStatus.Problem)]
    public void A_disk_without_windows_counts_from_32_gb(long totalGb, CheckStatus expected)
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("E:", 5, totalGb)]);
        Assert.Equal(expected, result.Status);
    }

    [Fact]
    public void A_small_windows_drive_still_counts()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 5, totalGb: 20)]);
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.Contains("The Windows drive", result.Explanation);
    }

    [Fact]
    public void Only_small_disks_without_windows_mean_the_check_could_not_run()
    {
        var result = DiskSpaceRule.Judge([Drive("R:", 5, totalGb: 20)]);
        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.Contains("recovery partitions", result.Explanation);
    }

    [Fact]
    public void Several_disks_are_listed_in_the_details()
    {
        var result = DiskSpaceRule.Judge([Drive("C:", 60), Drive("D:", 30)]);
        Assert.Equal(2, result.Details.Count);
        Assert.StartsWith("C: 60% free", result.Details[0]);
        Assert.StartsWith("D: 30% free", result.Details[1]);
        Assert.Equal("Every disk has at least 20% of its space free.", result.Explanation);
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
