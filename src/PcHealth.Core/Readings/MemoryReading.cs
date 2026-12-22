namespace PcHealth.Core.Readings;

/// <summary>How much memory (RAM) the PC has and how much is still free.</summary>
public sealed record MemoryReading(long TotalBytes, long AvailableBytes)
{
    public long UsedBytes => Math.Max(0, TotalBytes - AvailableBytes);

    /// <summary>Memory in use as a whole percent. The rule judges this number and the window shows it.</summary>
    public int UsedPercent => TotalBytes <= 0 ? 0 : (int)Math.Round(100.0 * UsedBytes / TotalBytes, MidpointRounding.AwayFromZero);
}
