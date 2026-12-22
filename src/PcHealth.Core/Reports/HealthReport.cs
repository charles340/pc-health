namespace PcHealth.Core.Reports;

/// <summary>
/// Everything a saved report holds. There is no field for the user's name,
/// the PC's name, a file path or an IP address, so a report can't contain
/// them by accident.
/// </summary>
/// <param name="CreatedAt">When the checks finished, in local time.</param>
/// <param name="WindowsVersion">Such as "Windows 11 Pro, version 25H2 (build 26200.7462)".</param>
/// <param name="Results">The results, problems first.</param>
/// <param name="AppVersion">The version of the app that made the report.</param>
public sealed record HealthReport(
    DateTime CreatedAt,
    string WindowsVersion,
    IReadOnlyList<CheckResult> Results,
    string AppVersion)
{
    /// <summary>Printed at the end of every report, so the reader knows what was held back.</summary>
    public const string LeftOutNote =
        "This report leaves out user names, file names, IP addresses and the name of the PC.";

    /// <summary>
    /// The name of the made-up PC when the results come from test mode, such
    /// as "a PC with a full disk". Null for a real PC.
    /// </summary>
    public string? SamplePcName { get; init; }

    /// <summary>
    /// The label a test mode report carries at the top, so nobody takes
    /// made-up results for a real PC. Null for a real PC.
    /// </summary>
    public string? TestModeNote => SamplePcName is null
        ? null
        : $"TEST MODE. These results are made up. They show {SamplePcName}, not a real one.";

    public ResultSummary Summary => ResultSummary.Of(Results);
}
