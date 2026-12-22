namespace PcHealth.Core.Settings;

/// <summary>
/// What the app remembers between runs. Test mode is not in here on
/// purpose: the app always starts by looking at the real PC.
/// </summary>
public sealed class AppSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    /// <summary>Start the health check as soon as the window opens.</summary>
    public bool CheckOnStart { get; set; }

    /// <summary>Pulls values back into range after a file was edited by hand.</summary>
    public void Normalize()
    {
        Version = CurrentVersion;
    }
}
