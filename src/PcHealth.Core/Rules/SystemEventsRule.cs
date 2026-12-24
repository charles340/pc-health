using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether Windows has recorded too many critical events lately.</summary>
public static class SystemEventsRule
{
    public const string Name = "Recent system errors";
    public const int DaysBack = 7;
    public const int ProblemFromCount = 3;

    /// <summary>How many events are listed in the details. The count always covers all of them.</summary>
    public const int MostListed = 10;

    public static CheckResult Judge(IReadOnlyList<CriticalEvent> events)
    {
        var status = StatusFor(events.Count);
        string value = events.Count == 0
            ? $"No critical events in the last {DaysBack} days"
            : $"{Format.Count(events.Count, "critical event")} in the last {DaysBack} days";

        return new CheckResult(Name, status, value, Explain(status, events.Count), Advise(status, events.Count))
        {
            Details = Describe(events),
        };
    }

    public static CheckStatus StatusFor(int count)
    {
        if (count >= ProblemFromCount)
            return CheckStatus.Problem;
        if (count > 0)
            return CheckStatus.Warning;
        return CheckStatus.Ok;
    }

    private static string[] Describe(IReadOnlyList<CriticalEvent> events)
    {
        var lines = events
            .OrderByDescending(e => e.Time)
            .Take(MostListed)
            .Select(e => $"{e.Source}, event {e.Id}, {Format.Moment(e.Time)}")
            .ToList();
        if (events.Count > MostListed)
            lines.Add($"and {events.Count - MostListed} more");
        return lines.ToArray();
    }

    private static string Explain(CheckStatus status, int count) => status switch
    {
        CheckStatus.Problem =>
            "Windows recorded several critical events this week. Repeated events point to a fault, such as the PC restarting by itself, a driver that keeps failing or a hardware problem.",
        CheckStatus.Warning when count == 1 =>
            "Windows recorded a critical event this week. A single event often comes from a power cut or from holding the power button to switch the PC off.",
        CheckStatus.Warning =>
            $"Windows recorded {count} critical events this week. Each can come from a power cut or from holding the power button to switch the PC off. If neither happened, the PC may have a fault.",
        _ => "Windows hasn't recorded any critical events this week.",
    };

    private static string Advise(CheckStatus status, int count) => status switch
    {
        CheckStatus.Problem =>
            "Save your work often and tell IT support. Send them this report: it lists the event sources and numbers they need.",
        CheckStatus.Warning when count == 1 =>
            "If the PC lost power or was switched off with the power button, nothing needs doing. If it restarted by itself, tell IT support and send them this report.",
        CheckStatus.Warning =>
            "If the PC lost power or was switched off with the power button each time, nothing needs doing. If it restarted by itself even once, tell IT support and send them this report.",
        _ => "Nothing to do.",
    };
}
