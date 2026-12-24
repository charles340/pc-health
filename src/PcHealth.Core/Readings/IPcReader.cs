namespace PcHealth.Core.Readings;

/// <summary>
/// Reads raw facts about a PC. It never decides whether a value is good or
/// bad: that is the job of the rules. Keeping the two apart means the rules
/// can be tested with made-up numbers, and the app can show a made-up PC.
/// </summary>
public interface IPcReader
{
    /// <summary>
    /// The disks with a drive letter that are ready to use. USB sticks,
    /// network shares and DVD drives are left out.
    /// </summary>
    IReadOnlyList<DriveReading> ReadDrives();

    MemoryReading ReadMemory();

    /// <summary>How long Windows has been running since it last started.</summary>
    TimeSpan ReadUptime();

    /// <summary>Tries the internet connection. Gives up after a few seconds at most.</summary>
    Task<NetworkReading> ReadNetworkAsync(CancellationToken cancel);

    /// <summary>Critical events that Windows wrote to its System log within the period.</summary>
    IReadOnlyList<CriticalEvent> ReadCriticalEvents(TimeSpan period);

    /// <summary>The physical disks and the health Windows reports for each.</summary>
    IReadOnlyList<PhysicalDiskReading> ReadPhysicalDisks();

    /// <summary>The Windows edition and version, for the top of the report.</summary>
    string ReadWindowsVersion();
}
