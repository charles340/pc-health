namespace PcHealth.Core;

/// <summary>The word shown for each status, in the window and in the report.</summary>
public static class StatusWords
{
    public static string For(CheckStatus status) => status switch
    {
        CheckStatus.Ok => "OK",
        CheckStatus.Warning => "Warning",
        CheckStatus.Problem => "Problem",
        _ => "Couldn't check",
    };
}
