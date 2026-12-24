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

    /// <summary>
    /// Where a result that just came in goes among the ones already shown:
    /// by status, then in the order the checks are declared. Checks finish
    /// in any order, and placing each result this way gives the same list
    /// <see cref="Sort"/> gives at the end, so nothing on screen has to move.
    /// </summary>
    /// <param name="shown">The results on screen, already in this order.</param>
    /// <param name="checkNames">The names of the checks in the order they are declared.</param>
    public static int IndexFor(IReadOnlyList<CheckResult> shown, CheckResult incoming, IReadOnlyList<string> checkNames)
    {
        var place = Place(incoming, checkNames);
        int index = 0;
        while (index < shown.Count && Place(shown[index], checkNames).CompareTo(place) < 0)
            index++;
        return index;
    }

    private static (int Rank, int Position) Place(CheckResult result, IReadOnlyList<string> checkNames)
    {
        for (int position = 0; position < checkNames.Count; position++)
        {
            if (checkNames[position] == result.Name)
                return (Rank(result.Status), position);
        }

        // A result of no known check goes last within its status.
        return (Rank(result.Status), int.MaxValue);
    }
}
