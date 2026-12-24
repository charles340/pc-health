using PcHealth.Core.Readings;

namespace PcHealth.Core.Samples;

/// <summary>
/// The made-up PCs of test mode. Between them they produce every kind of
/// result: OK, warning, problem and couldn't check.
/// </summary>
public static class SamplePcs
{
    private const long Gb = 1024L * 1024 * 1024;

    /// <summary>Every check passes.</summary>
    public static SamplePc Healthy { get; } = new()
    {
        Name = "a healthy PC",
        Drives = [new DriveReading("C:", 512 * Gb, 310 * Gb, IsWindowsDrive: true)],
        Memory = new MemoryReading(16 * Gb, 9 * Gb),
        Uptime = new TimeSpan(days: 2, hours: 3, minutes: 0, seconds: 0),
        Network = new NetworkReading(true, true, TimeSpan.FromMilliseconds(24)),
        PhysicalDisks = [new PhysicalDiskReading("Contoso SSD 512GB", DiskHealth.Healthy)],
    };

    /// <summary>The system disk is almost full, and a few other things have started to slip.</summary>
    public static SamplePc FullDisk { get; } = new()
    {
        Name = "a PC with a full disk",
        Drives =
        [
            new DriveReading("C:", 256 * Gb, 10 * Gb, IsWindowsDrive: true),
            new DriveReading("D:", 1000 * Gb, 150 * Gb),
        ],
        // 14 GB of 16 GB in use is 87.5%, which shows as 88%.
        Memory = new MemoryReading(16 * Gb, 2 * Gb),
        Uptime = new TimeSpan(days: 12, hours: 5, minutes: 0, seconds: 0),
        Network = new NetworkReading(true, true, TimeSpan.FromMilliseconds(31)),
        CriticalEvents = [("Kernel-Power", 41, TimeSpan.FromDays(2) + TimeSpan.FromHours(4))],
        PhysicalDisks =
        [
            new PhysicalDiskReading("Contoso SSD 256GB", DiskHealth.Healthy),
            new PhysicalDiskReading("Fabrikam HDD 1TB", DiskHealth.Healthy),
        ],
    };

    /// <summary>Offline, long overdue for a restart, with a worn disk and an event log it can't read.</summary>
    public static SamplePc NoInternet { get; } = new()
    {
        Name = "a PC with no internet",
        Drives = [new DriveReading("C:", 512 * Gb, 180 * Gb, IsWindowsDrive: true)],
        Memory = new MemoryReading(8 * Gb, 3 * Gb),
        Uptime = new TimeSpan(days: 41, hours: 7, minutes: 0, seconds: 0),
        Network = new NetworkReading(false, false, TimeSpan.FromSeconds(3)),
        EventLogFailure = "Windows refused access to the System event log.",
        PhysicalDisks = [new PhysicalDiskReading("Contoso SSD 512GB", DiskHealth.Warning)],
    };

    public static IReadOnlyList<SamplePc> All { get; } = [Healthy, FullDisk, NoInternet];
}
