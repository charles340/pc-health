using PcHealth.Core.Checks;
using PcHealth.Core.Readings;

namespace PcHealth.Core.Samples;

/// <summary>
/// A made-up PC for test mode. It hands out fixed readings in place of
/// real ones, and the same rules judge them. Nothing on the real PC is read.
/// </summary>
public sealed record SamplePc : IPcReader
{
    /// <summary>How the sample is named in the window and in a report, such as "a PC with a full disk".</summary>
    public required string Name { get; init; }

    public required IReadOnlyList<DriveReading> Drives { get; init; }

    public required MemoryReading Memory { get; init; }

    public required TimeSpan Uptime { get; init; }

    public required NetworkReading Network { get; init; }

    /// <summary>
    /// A real network check takes a moment. Waiting this long lets the
    /// progress bar be seen in test mode.
    /// </summary>
    public TimeSpan NetworkDelay { get; init; } = TimeSpan.FromMilliseconds(900);

    /// <summary>Each event with how long ago it happened, so the times stay recent whenever the sample is shown.</summary>
    public IReadOnlyList<(string Source, int Id, TimeSpan Ago)> CriticalEvents { get; init; } = [];

    /// <summary>When set, reading the event log fails with this reason, to show a check that couldn't run.</summary>
    public string? EventLogFailure { get; init; }

    public required IReadOnlyList<PhysicalDiskReading> PhysicalDisks { get; init; }

    public string WindowsVersion { get; init; } = "Windows 11 Pro, version 25H2 (build 26200.7462)";

    public IReadOnlyList<DriveReading> ReadDrives() => Drives;

    public MemoryReading ReadMemory() => Memory;

    public TimeSpan ReadUptime() => Uptime;

    public async Task<NetworkReading> ReadNetworkAsync(CancellationToken cancel)
    {
        await Task.Delay(NetworkDelay, cancel);
        return Network;
    }

    public IReadOnlyList<CriticalEvent> ReadCriticalEvents(TimeSpan period)
    {
        if (EventLogFailure is not null)
            throw new CheckUnavailableException(EventLogFailure);

        var now = DateTime.Now;
        return CriticalEvents
            .Where(e => e.Ago <= period)
            .Select(e => new CriticalEvent(e.Source, e.Id, now - e.Ago))
            .ToArray();
    }

    public IReadOnlyList<PhysicalDiskReading> ReadPhysicalDisks() => PhysicalDisks;

    public string ReadWindowsVersion() => WindowsVersion;
}
