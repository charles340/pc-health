namespace PcHealth.Core.Checks;

/// <summary>
/// Thrown by a reader when a check can't run on this PC. The message is
/// shown to the user and saved in the report, so it must be plain words
/// with no file paths, user names or PC names in it.
/// </summary>
public sealed class CheckUnavailableException : Exception
{
    public CheckUnavailableException(string reason, Exception? inner = null)
        : base(reason, inner)
    {
    }
}
