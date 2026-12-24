namespace PcHealth.Core.Readings;

/// <summary>The size and free space of one drive letter, as Windows reports them.</summary>
/// <param name="Name">The drive letter with a colon, such as "C:".</param>
/// <param name="IsWindowsDrive">True for the drive Windows runs from.</param>
public sealed record DriveReading(string Name, long TotalBytes, long FreeBytes, bool IsWindowsDrive = false)
{
    /// <summary>
    /// Free space as a whole percent, rounded down. The rule judges this
    /// number and the window shows it, so the two can never disagree.
    /// </summary>
    public int FreePercent => TotalBytes <= 0 ? 0 : (int)(100 * FreeBytes / TotalBytes);
}
