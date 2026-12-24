using PcHealth.Core;
using PcHealth.Core.Readings;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class DiskHealthRuleTests
{
    private static PhysicalDiskReading Disk(DiskHealth health, string model = "Contoso SSD 500GB") => new(model, health);

    [Theory]
    [InlineData(DiskHealth.Healthy, CheckStatus.Ok)]
    [InlineData(DiskHealth.Warning, CheckStatus.Warning)]
    [InlineData(DiskHealth.Unhealthy, CheckStatus.Problem)]
    public void Status_follows_what_windows_reports(DiskHealth health, CheckStatus expected)
    {
        Assert.Equal(expected, DiskHealthRule.Judge([Disk(health)]).Status);
    }

    [Fact]
    public void The_worst_disk_decides_the_result_and_is_named()
    {
        var result = DiskHealthRule.Judge(
        [
            Disk(DiskHealth.Healthy, "Good disk"),
            Disk(DiskHealth.Warning, "Worn disk"),
            Disk(DiskHealth.Unhealthy, "Failing disk"),
        ]);
        Assert.Equal(CheckStatus.Problem, result.Status);
        Assert.Equal("Failing disk: Windows reports it unhealthy", result.Value);
    }

    [Fact]
    public void A_warning_names_the_disk()
    {
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Healthy, "Good disk"), Disk(DiskHealth.Warning, "Worn disk")]);
        Assert.Equal("Worn disk: Windows reports a warning", result.Value);
        Assert.Contains("backed up", result.Advice);
    }

    [Fact]
    public void One_healthy_disk_shows_its_model()
    {
        Assert.Equal("Contoso SSD 500GB: healthy", DiskHealthRule.Judge([Disk(DiskHealth.Healthy)]).Value);
    }

    [Fact]
    public void Several_disks_are_listed_in_the_details()
    {
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Healthy, "First"), Disk(DiskHealth.Healthy, "Second")]);
        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.Equal("All 2 disks are healthy", result.Value);
        Assert.Equal(["First: healthy", "Second: healthy"], result.Details);
    }

    [Fact]
    public void A_disk_without_health_information_is_not_called_healthy()
    {
        var result = DiskHealthRule.Judge(
        [
            Disk(DiskHealth.Healthy, "First"),
            Disk(DiskHealth.Unknown, "Second"),
            Disk(DiskHealth.Healthy, "Third"),
        ]);
        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.Equal("2 of 3 disks healthy, 1 not reported", result.Value);
        Assert.Contains("no health at all for 1 disk.", result.Explanation);
        Assert.Equal(["First: healthy", "Second: not reported", "Third: healthy"], result.Details);
    }

    [Fact]
    public void A_single_disk_without_health_information_means_the_check_could_not_run()
    {
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Unknown)]);
        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.DoesNotContain("healthy", result.Value);
    }

    [Fact]
    public void A_fault_is_named_ahead_of_a_disk_without_health_information()
    {
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Unknown, "Silent disk"), Disk(DiskHealth.Warning, "Worn disk")]);
        Assert.Equal("Worn disk: Windows reports a warning", result.Value);
    }

    [Fact]
    public void No_disks_means_the_check_could_not_run()
    {
        Assert.Equal(CheckStatus.CouldNotCheck, DiskHealthRule.Judge([]).Status);
    }

    [Fact]
    public void Disks_without_health_information_mean_the_check_could_not_run()
    {
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Unknown), Disk(DiskHealth.Unknown)]);
        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.Contains("doesn't report the health", result.Explanation);
    }
}
