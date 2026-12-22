using System.ComponentModel;
using System.Diagnostics;

namespace PcHealth.UI;

internal static class Shell
{
    /// <summary>Opens a file with its usual program, or a link in the browser. False when Windows couldn't.</summary>
    public static bool Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>Opens Explorer with the file selected.</summary>
    public static bool ShowInFolder(string file)
    {
        try
        {
            Process.Start("explorer.exe", $"/select,\"{file}\"")?.Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
