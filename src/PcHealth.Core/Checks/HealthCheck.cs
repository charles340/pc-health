using PcHealth.Core.Readings;

namespace PcHealth.Core.Checks;

/// <summary>
/// One check: its name, and a function that reads the PC and hands the
/// reading to a rule.
/// </summary>
public sealed record HealthCheck(string Name, Func<IPcReader, CancellationToken, Task<CheckResult>> Run)
{
    /// <summary>For checks whose reading comes back at once, without waiting on the network.</summary>
    public static HealthCheck From(string name, Func<IPcReader, CheckResult> run) =>
        new(name, (pc, _) => Task.FromResult(run(pc)));
}
