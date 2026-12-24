namespace PcHealth.Core.Readings;

/// <summary>How much memory (RAM) the PC has and how much is still free.</summary>
public sealed record MemoryReading(long TotalBytes, long AvailableBytes)
{
    public long UsedBytes => Math.Max(0, TotalBytes - AvailableBytes);

    /// <summary>
    /// Memory in use as a whole percent, rounded up. The rule judges this
    /// number and the window shows it. Rounding up is the mirror of the free
    /// disk space, which rounds down: 90.4% is over 90 and shows as 91%.
    /// </summary>
    public int UsedPercent => TotalBytes <= 0 ? 0 : (int)Math.Min(100, (100 * UsedBytes + TotalBytes - 1) / TotalBytes);
}
