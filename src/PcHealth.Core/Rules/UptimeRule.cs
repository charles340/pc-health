namespace PcHealth.Core.Rules;

/// <summary>Decides whether the PC has gone too long without a restart.</summary>
public static class UptimeRule
{
    public const string Name = "Time since last restart";
    public static readonly TimeSpan WarningAfter = TimeSpan.FromDays(7);
    public static readonly TimeSpan ProblemAfter = TimeSpan.FromDays(30);

    // With Fast Startup turned on, Shut down saves the Windows session to
    // disk and loads it again at power on, so only Restart starts Windows fresh.
    private const string RestartAdvice =
        "Save your work and restart the PC. Choose Restart and not Shut down: with Fast Startup turned on, shutting down doesn't fully restart Windows.";

    public static CheckResult Judge(TimeSpan sinceRestart)
    {
        var status = StatusFor(sinceRestart);
        return new CheckResult(Name, status, Format.Duration(sinceRestart), Explain(status), Advise(status));
    }

    public static CheckStatus StatusFor(TimeSpan sinceRestart)
    {
        // The value is shown in days and whole hours, so whole hours are
        // judged. 7 days and 30 minutes shows as "7 days" and is not over 7 days.
        var shown = new TimeSpan(sinceRestart.Ticks / TimeSpan.TicksPerHour * TimeSpan.TicksPerHour);
        if (shown > ProblemAfter)
            return CheckStatus.Problem;
        if (shown > WarningAfter)
            return CheckStatus.Warning;
        return CheckStatus.Ok;
    }

    private static string Explain(CheckStatus status) => status switch
    {
        CheckStatus.Problem =>
            "The PC hasn't been restarted for over a month. Security updates are probably waiting for a restart, and until then they don't protect the PC.",
        CheckStatus.Warning =>
            "The PC hasn't been restarted for over a week. Updates wait for a restart, and programs that stay open for days slowly use more memory.",
        _ => "The PC was restarted within the last 7 days.",
    };

    private static string Advise(CheckStatus status) => status == CheckStatus.Ok ? "Nothing to do." : RestartAdvice;
}
