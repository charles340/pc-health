using PcHealth.Core;
using PcHealth.Core.Readings;

namespace PcHealth.Tests;

/// <summary>A PC whose readings are set by the test. It starts out healthy.</summary>
internal sealed class FakePc : IPcReader
{
    private const long Gb = 1024L * 1024 * 1024;

    public Func<IReadOnlyList<DriveReading>> Drives { get; set; } = () => [new DriveReading("C:", 500 * Gb, 300 * Gb, IsWindowsDrive: true)];

    public Func<MemoryReading> Memory { get; set; } = () => new MemoryReading(16 * Gb, 10 * Gb);

    public Func<TimeSpan> Uptime { get; set; } = () => TimeSpan.FromHours(5);

    public Func<NetworkReading> Network { get; set; } = () => new NetworkReading(true, true, TimeSpan.FromMilliseconds(20));

    public Func<IReadOnlyList<CriticalEvent>> CriticalEvents { get; set; } = () => [];

    public IReadOnlyList<CriticalEvent> ReadCriticalEvents(TimeSpan period) => CriticalEvents();

    public Func<IReadOnlyList<PhysicalDiskReading>> PhysicalDisks { get; set; } =
        () => [new PhysicalDiskReading("Contoso SSD 500GB", DiskHealth.Healthy)];

    public IReadOnlyList<PhysicalDiskReading> ReadPhysicalDisks() => PhysicalDisks();

    public string ReadWindowsVersion() => "Windows 11 Pro, version 25H2 (build 26200.7462)";

    public IReadOnlyList<DriveReading> ReadDrives() => Drives();

    public MemoryReading ReadMemory() => Memory();

    public TimeSpan ReadUptime() => Uptime();

    public Task<NetworkReading> ReadNetworkAsync(CancellationToken cancel) => Task.FromResult(Network());
}

internal static class Results
{
    public static CheckResult With(string name, CheckStatus status) =>
        new(name, status, "value", "explanation", "advice");
}
