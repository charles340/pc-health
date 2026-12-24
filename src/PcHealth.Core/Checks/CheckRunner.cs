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

    public int CheckCount => _checks.Count;

    /// <summary>The names of the checks in the order they are declared.</summary>
    public IReadOnlyList<string> CheckNames => _checks.Select(check => check.Name).ToArray();

    /// <summary>
    /// Runs every check at the same time and returns the results with the
    /// problems first. Task.Run moves each check to a background thread, so
    /// the thread that called this (the window's) is never blocked.
    /// </summary>
    /// <param name="progress">Gets each result as soon as its check finishes.</param>
    public async Task<IReadOnlyList<CheckResult>> RunAsync(
        IProgress<CheckResult>? progress = null, CancellationToken cancel = default)
    {
        var results = await Task.WhenAll(_checks.Select(check => RunOneAsync(check, progress, cancel)));
        return ResultOrder.Sort(results);
    }

    /// <summary>
    /// Runs one check and always comes back with a result. A check that
    /// throws or takes too long becomes "Couldn't check" with the reason,
    /// so it can't take the other checks down with it.
    /// </summary>
    private async Task<CheckResult> RunOneAsync(
        HealthCheck check, IProgress<CheckResult>? progress, CancellationToken cancel)
    {
        CheckResult result;
        try
        {
            result = await Task.Run(() => check.Run(_pc, cancel), cancel).WaitAsync(_timeLimit, cancel);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            // The caller asked to stop. That isn't a failed check.
            throw;
        }
        catch (Exception error)
        {
            result = CheckResult.CouldNotCheck(check.Name, FailureReason.For(error));
        }

        progress?.Report(result);
        return result;
    }
}
