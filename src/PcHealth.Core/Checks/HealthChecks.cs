using PcHealth.Core.Rules;

namespace PcHealth.Core.Checks;

/// <summary>Every check the app runs. Each line pairs a reading with the rule that judges it.</summary>
public static class HealthChecks
{
    public static IReadOnlyList<HealthCheck> All { get; } =
    [
        HealthCheck.From(DiskSpaceRule.Name, pc => DiskSpaceRule.Judge(pc.ReadDrives())),
        HealthCheck.From(MemoryRule.Name, pc => MemoryRule.Judge(pc.ReadMemory())),
        HealthCheck.From(UptimeRule.Name, pc => UptimeRule.Judge(pc.ReadUptime())),
        new(NetworkRule.Name, async (pc, cancel) => NetworkRule.Judge(await pc.ReadNetworkAsync(cancel))),
        HealthCheck.From(SystemEventsRule.Name,
            pc => SystemEventsRule.Judge(pc.ReadCriticalEvents(TimeSpan.FromDays(SystemEventsRule.DaysBack)))),
        HealthCheck.From(DiskHealthRule.Name, pc => DiskHealthRule.Judge(pc.ReadPhysicalDisks())),
    ];
}
