using System.Security;
using Microsoft.Win32;

namespace PcHealth.Core.Windows;

/// <summary>Reads the Windows edition and version from the registry, where winver gets them.</summary>
internal static class WindowsVersionReader
{
    private const string VersionKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public static string Read()
    {
        int build = Environment.OSVersion.Version.Build;
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(VersionKey);
            return WindowsVersionText.Describe(
                key?.GetValue("ProductName") as string,
                key?.GetValue("DisplayVersion") as string,
                build,
                key?.GetValue("UBR") as int? ?? 0);
        }
        catch (Exception error) when (error is SecurityException or UnauthorizedAccessException or IOException)
        {
            // The build number alone still tells IT support which Windows this is.
            return WindowsVersionText.Describe(null, null, build, 0);
        }
    }
}
