using PcHealth.Core.Readings;

namespace PcHealth.Core.Checks;

/// <summary>Runs the checks against one PC and collects the results.</summary>
public sealed class CheckRunner
{
    /// <summary>A check that hasn't answered after this long is given up on.</summary>
    public static readonly TimeSpan DefaultTimeLimit = TimeSpan.FromSeconds(15);

    private readonly IPcReader _pc;
    private readonly IReadOnlyList<HealthCheck> _checks;
    private readonly TimeSpan _timeLimit;

    public CheckRunner(IPcReader pc, IReadOnlyList<HealthCheck>? checks = null, TimeSpan? timeLimit = null)
    {
        _pc = pc;
        _checks = checks ?? HealthChecks.All;
        _timeLimit = timeLimit ?? DefaultTimeLimit;
    }

    /// <summary>
    /// Runs every check at the same time and returns the results in the
    /// order of the checks. Task.Run moves each check to a background
    /// thread, so the thread that called this (the window's) is never blocked.
    /// </summary>
    public async Task<IReadOnlyList<CheckResult>> RunAsync(CancellationToken cancel = default)
    {
        return await Task.WhenAll(_checks.Select(check => RunOneAsync(check, cancel)));
    }

    /// <summary>
    /// Runs one check and always comes back with a result. A check that
    /// throws or takes too long becomes "Couldn't check" with the reason,
    /// so it can't take the other checks down with it.
    /// </summary>
    private async Task<CheckResult> RunOneAsync(HealthCheck check, CancellationToken cancel)
    {
        try
        {
            return await Task.Run(() => check.Run(_pc, cancel), cancel).WaitAsync(_timeLimit, cancel);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            // The caller asked to stop. That isn't a failed check.
            throw;
        }
        catch (Exception error)
        {
            return CheckResult.CouldNotCheck(check.Name, FailureReason.For(error));
        }
    }
}
