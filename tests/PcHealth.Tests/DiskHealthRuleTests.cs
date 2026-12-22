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
        var result = DiskHealthRule.Judge([Disk(DiskHealth.Healthy, "First"), Disk(DiskHealth.Unknown, "Second")]);
        Assert.Equal(CheckStatus.Ok, result.Status);
        Assert.Equal("All 2 disks are healthy", result.Value);
        Assert.Equal(["First: healthy", "Second: not reported"], result.Details);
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
