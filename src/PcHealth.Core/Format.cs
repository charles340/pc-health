using System.Globalization;

namespace PcHealth.Core;

/// <summary>
/// Turns numbers into text. Everything uses the invariant culture, so the
/// English sentences read the same whatever the PC's region is set to.
/// </summary>
public static class Format
{
    private const double Gigabyte = 1024d * 1024 * 1024;
    private const double Megabyte = 1024d * 1024;

    /// <summary>"237 GB", "7.6 GB" or "512 MB".</summary>
    public static string Size(long bytes)
    {
        double gb = bytes / Gigabyte;
        if (gb >= 10)
            return Math.Round(gb).ToString("0", CultureInfo.InvariantCulture) + " GB";
        if (gb >= 1)
            return gb.ToString("0.#", CultureInfo.InvariantCulture) + " GB";
        return Math.Round(bytes / Megabyte).ToString("0", CultureInfo.InvariantCulture) + " MB";
    }
}
