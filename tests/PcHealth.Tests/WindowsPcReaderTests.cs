using System.Diagnostics;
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
        var period = TimeSpan.FromDays(7);
        var events = _pc.ReadCriticalEvents(period);
        Assert.All(events, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Source));
            Assert.True(e.Time > DateTime.Now - period - TimeSpan.FromMinutes(5));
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
