using System.Diagnostics;
using PcHealth.Core.Checks;
using PcHealth.Core.Windows;

namespace PcHealth.Tests;

/// <summary>
/// These read the PC the tests run on, so they only check that each reading
/// comes back and makes sense, not what its value is.
/// </summary>
public sealed class WindowsPcReaderTests
{
    private readonly WindowsPcReader _pc = new();

    [Fact]
    public void Drives_have_a_letter_and_a_size()
    {
        var drives = _pc.ReadDrives();
        Assert.NotEmpty(drives);
        Assert.All(drives, drive =>
        {
            Assert.Matches("^[A-Z]:$", drive.Name);
            Assert.True(drive.TotalBytes > 0);
            Assert.InRange(drive.FreeBytes, 0, drive.TotalBytes);
        });
    }

    [Fact]
    public void One_drive_is_the_windows_drive()
    {
        var windows = Assert.Single(_pc.ReadDrives(), drive => drive.IsWindowsDrive);
        Assert.StartsWith(windows.Name, Environment.SystemDirectory, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Memory_has_a_total_and_less_than_that_free()
    {
        var memory = _pc.ReadMemory();
        Assert.True(memory.TotalBytes > 0);
        Assert.InRange(memory.AvailableBytes, 0, memory.TotalBytes);
    }

    [Fact]
    public void Uptime_is_more_than_nothing()
    {
        Assert.True(_pc.ReadUptime() > TimeSpan.Zero);
    }

    [Fact]
    public void Critical_events_fall_inside_the_period_asked_for()
    {
        // A year and not the week the app asks for: most PCs have no critical
        // event in a week, and then there would be nothing here to check.
        var period = TimeSpan.FromDays(365);
        var slack = TimeSpan.FromMinutes(5);

        var events = _pc.ReadCriticalEvents(period);

        Assert.All(events, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Source));
            Assert.InRange(e.Time, DateTime.Now - period - slack, DateTime.Now + slack);
        });
        Assert.Equal(events.OrderByDescending(e => e.Time), events);
    }

    [Fact]
    public void A_shorter_period_gives_the_newest_events_of_a_longer_one()
    {
        var week = _pc.ReadCriticalEvents(TimeSpan.FromDays(7));
        var year = _pc.ReadCriticalEvents(TimeSpan.FromDays(365));

        var weekAgo = DateTime.Now - TimeSpan.FromDays(7);
        var slack = TimeSpan.FromMinutes(5);

        Assert.Equal(week, year.Take(week.Count));
        Assert.All(week, e => Assert.True(e.Time > weekAgo - slack));
        Assert.All(year.Skip(week.Count), e => Assert.True(e.Time < weekAgo + slack));
    }

    [Fact]
    public void Physical_disks_come_back_or_the_reader_says_why_not()
    {
        // Some build machines are virtual and have no disk health to report.
        try
        {
            Assert.All(_pc.ReadPhysicalDisks(), disk => Assert.False(string.IsNullOrWhiteSpace(disk.Model)));
        }
        catch (CheckUnavailableException unavailable)
        {
            Assert.False(string.IsNullOrWhiteSpace(unavailable.Message));
        }
    }

    [Fact]
    public async Task Every_check_gives_a_result_on_a_real_pc()
    {
        var results = await new CheckRunner(_pc).RunAsync();
        Assert.Equal(HealthChecks.All.Count, results.Count);
        Assert.All(results, result =>
        {
            Assert.False(string.IsNullOrWhiteSpace(result.Value));
            Assert.False(string.IsNullOrWhiteSpace(result.Explanation));
            Assert.False(string.IsNullOrWhiteSpace(result.Advice));
        });
    }

    [Fact]
    public async Task Network_reading_comes_back_within_its_time_limit()
    {
        // Passes online and offline: what counts is that it never hangs.
        var watch = Stopwatch.StartNew();
        var network = await _pc.ReadNetworkAsync(CancellationToken.None);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"Took {watch.Elapsed.TotalSeconds:0.0} seconds.");
        Assert.True(network.LookupTime >= TimeSpan.Zero);
    }
}
