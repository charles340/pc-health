namespace PcHealth.Core;

/// <summary>The results of one run boiled down to a headline and a count per status.</summary>
/// <param name="Status">The most serious status among the results.</param>
/// <param name="Headline">One sentence for someone who reads nothing else.</param>
/// <param name="Counts">Such as "1 problem, 2 warnings, 3 OK".</param>
public sealed record ResultSummary(CheckStatus Status, string Headline, string Counts)
{
    public static ResultSummary Of(IReadOnlyCollection<CheckResult> results)
    {
        int problems = results.Count(r => r.Status == CheckStatus.Problem);
        int warnings = results.Count(r => r.Status == CheckStatus.Warning);
        int notChecked = results.Count(r => r.Status == CheckStatus.CouldNotCheck);
        int ok = results.Count(r => r.Status == CheckStatus.Ok);

        var parts = new List<string>();
        if (problems > 0)
            parts.Add(Format.Count(problems, "problem"));
        if (warnings > 0)
            parts.Add(Format.Count(warnings, "warning"));
        if (notChecked > 0)
            parts.Add($"{notChecked} couldn't be checked");
        if (ok > 0)
            parts.Add($"{ok} OK");
        string counts = parts.Count > 0 ? string.Join(", ", parts) : "No checks were run";

        if (problems > 0)
            return new ResultSummary(CheckStatus.Problem, "This PC needs attention", counts);
        if (warnings > 0)
            return new ResultSummary(CheckStatus.Warning, "This PC works, but something needs a look", counts);
        if (notChecked > 0)
            return new ResultSummary(CheckStatus.CouldNotCheck, "No problems found, but not everything could be checked", counts);
        return new ResultSummary(CheckStatus.Ok, "This PC looks healthy", counts);
    }
}
