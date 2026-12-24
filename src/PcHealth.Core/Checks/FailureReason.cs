using System.Security;

namespace PcHealth.Core.Checks;

/// <summary>Says in plain words why a check couldn't run.</summary>
internal static class FailureReason
{
    public static string For(Exception error) => error switch
    {
        CheckUnavailableException => error.Message,
        // The runner can't stop a check. It only stops waiting for it.
        TimeoutException => "The check took too long, so the app stopped waiting for it.",
        UnauthorizedAccessException or SecurityException =>
            "Windows refused access. This check may need an administrator account.",
        PlatformNotSupportedException or NotSupportedException =>
            "This PC doesn't support this check.",

        // Only the kind of error is shown. Its message could hold a file
        // path or a user name, and this text ends up in the report.
        _ => $"The check stopped with an unexpected error ({error.GetType().Name}).",
    };
}
