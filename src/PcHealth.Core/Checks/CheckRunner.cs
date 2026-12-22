using PcHealth.Core.Readings;

namespace PcHealth.Core.Checks;

/// <summary>Runs the checks against one PC and collects the results.</summary>
public sealed class CheckRunner
{
    private readonly IPcReader _pc;
    private readonly IReadOnlyList<HealthCheck> _checks;

    public CheckRunner(IPcReader pc, IReadOnlyList<HealthCheck>? checks = null)
    {
        _pc = pc;
        _checks = checks ?? HealthChecks.All;
    }

    /// <summary>
    /// Runs every check at the same time and returns the results in the
    /// order of the checks. Task.Run moves each check to a background
    /// thread, so the thread that called this (the window's) is never blocked.
    /// </summary>
    public async Task<IReadOnlyList<CheckResult>> RunAsync(CancellationToken cancel = default)
    {
        var running = _checks.Select(check => Task.Run(() => check.Run(_pc, cancel), cancel));
        return await Task.WhenAll(running);
    }
}
