namespace PcHealth.Core.Readings;

/// <summary>The health Windows reports for a disk, from its own monitoring of the hardware.</summary>
public enum DiskHealth
{
    Healthy,
    Warning,
    Unhealthy,

    /// <summary>Windows knows the disk but has no health information for it.</summary>
    Unknown,
}

/// <summary>One physical disk and its health. The model name is kept, the serial number is not.</summary>
public sealed record PhysicalDiskReading(string Model, DiskHealth Health);
