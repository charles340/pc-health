using System.Globalization;

namespace PcHealth.Core.Windows;

/// <summary>Writes the Windows version the way people say it.</summary>
public static class WindowsVersionText
{
    /// <summary>The first build of Windows 11. Its registry still says "Windows 10" in the product name.</summary>
    private const int FirstWindows11Build = 22000;

    /// <summary>"Windows 11 Pro, version 25H2 (build 26200.7462)". Parts that are missing are left out.</summary>
    public static string Describe(string? productName, string? displayVersion, int build, int revision)
    {
        string name = string.IsNullOrWhiteSpace(productName) ? "Windows" : productName.Trim();
        if (build >= FirstWindows11Build && name.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase))
            name = "Windows 11" + name["Windows 10".Length..];

        string text = name;
        if (!string.IsNullOrWhiteSpace(displayVersion))
            text += ", version " + displayVersion.Trim();
        if (build > 0)
        {
            string number = build.ToString(CultureInfo.InvariantCulture);
            if (revision > 0)
                number += "." + revision.ToString(CultureInfo.InvariantCulture);
            text += $" (build {number})";
        }
        return text;
    }
}
