namespace PcHealth.Core;

/// <summary>
/// The outcome of one check, in words a person who isn't technical can read.
/// </summary>
/// <param name="Name">Which check this is, such as "Free disk space".</param>
/// <param name="Status">OK, warning, problem or couldn't check.</param>
/// <param name="Value">What was measured, such as "C: 8% free".</param>
/// <param name="Explanation">What the value means for the person using the PC.</param>
/// <param name="Advice">What to do next.</param>
public sealed record CheckResult(
    string Name,
    CheckStatus Status,
    string Value,
    string Explanation,
    string Advice)
{
    /// <summary>Extra lines shown when the result is opened, such as one line per disk.</summary>
    public IReadOnlyList<string> Details { get; init; } = [];

    /// <summary>The result for a check that couldn't run, with the reason in plain words.</summary>
    public static CheckResult CouldNotCheck(string name, string reason) => new(
        name,
        CheckStatus.CouldNotCheck,
        "Couldn't check",
        reason,
        "The other results aren't affected. If you need this one, show this message to IT support.");
}
