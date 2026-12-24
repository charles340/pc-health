using System.Management;
using System.Runtime.InteropServices;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;

namespace PcHealth.Core.Windows;

/// <summary>
/// Asks WMI for the disks and their health. MSFT_PhysicalDisk is the class
/// behind the Get-PhysicalDisk command, and a normal user account may read it.
/// </summary>
internal static class PhysicalDiskReader
{
    private const string StorageNamespace = @"\\.\root\Microsoft\Windows\Storage";
    private const string Query = "SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk";

    public static IReadOnlyList<PhysicalDiskReading> Read()
    {
        var disks = new List<PhysicalDiskReading>();
        try
        {
            using var searcher = new ManagementObjectSearcher(StorageNamespace, Query);
            searcher.Options.Timeout = TimeSpan.FromSeconds(10);
            using var found = searcher.Get();
            foreach (var disk in found)
            {
                using (disk)
                {
                    string model = (disk["FriendlyName"] as string)?.Trim() ?? "";
                    disks.Add(new PhysicalDiskReading(
                        model.Length > 0 ? model : "Disk " + (disks.Count + 1),
                        ToHealth(disk["HealthStatus"])));
                }
            }
        }
        catch (ManagementException error)
        {
            throw new CheckUnavailableException(ReasonFor(error.ErrorCode), error);
        }
        catch (UnauthorizedAccessException error)
        {
            throw new CheckUnavailableException("Windows refused access to the disk health information.", error);
        }
        catch (Exception error) when (error is COMException or PlatformNotSupportedException)
        {
            throw new CheckUnavailableException("The Windows service that reports disk health (WMI) didn't answer.", error);
        }
        return disks;
    }

    /// <summary>
    /// Why WMI didn't answer, as a fixed sentence. An error nobody planned
    /// for shows only the name of its code, never its message.
    /// </summary>
    internal static string ReasonFor(ManagementStatus code) => code switch
    {
        ManagementStatus.AccessDenied =>
            "Windows refused access to the disk health information.",

        // Older or cut-down Windows versions don't have the storage classes.
        ManagementStatus.InvalidClass or ManagementStatus.InvalidNamespace =>
            "This version of Windows doesn't report disk health.",

        ManagementStatus.Timedout =>
            "Windows took too long to answer about disk health. Run the check again.",

        _ => $"Windows couldn't report disk health this time (WMI error {code}). Run the check again.",
    };

    /// <summary>HealthStatus is a number: 0 healthy, 1 warning, 2 unhealthy, 5 unknown.</summary>
    private static DiskHealth ToHealth(object? status) => status switch
    {
        ushort and 0 => DiskHealth.Healthy,
        ushort and 1 => DiskHealth.Warning,
        ushort and 2 => DiskHealth.Unhealthy,
        _ => DiskHealth.Unknown,
    };
}
