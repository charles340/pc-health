namespace PcHealth.Core;

/// <summary>What a check concluded.</summary>
public enum CheckStatus
{
    Ok,
    Warning,
    Problem,

    /// <summary>The check couldn't run, so nothing is known either way.</summary>
    CouldNotCheck,
}
