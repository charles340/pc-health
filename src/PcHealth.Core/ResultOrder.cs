namespace PcHealth.Core;

/// <summary>
/// The order results are shown in: problems first, then warnings, then
/// checks that couldn't run, then everything that is OK. The reader sees
/// what needs doing without scrolling.
/// </summary>
public static class ResultOrder
{
    public static int Rank(CheckStatus status) => status switch
    {
        CheckStatus.Problem => 0,
        CheckStatus.Warning => 1,
        CheckStatus.CouldNotCheck => 2,
        _ => 3,
    };

    /// <summary>Sorts by status. Results with the same status keep the order they came in.</summary>
    public static IReadOnlyList<CheckResult> Sort(IEnumerable<CheckResult> results) =>
        results.OrderBy(r => Rank(r.Status)).ToArray();
}
