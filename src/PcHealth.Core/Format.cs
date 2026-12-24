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

    /// <summary>"237 GB", "7.6 GB" or "512 MB", rounded to the nearest.</summary>
    public static string Size(long bytes) =>
        Size(bytes, number => Math.Round(number, MidpointRounding.AwayFromZero));

    /// <summary>
    /// The same, rounded down. For a free size next to a percent that is
    /// rounded down too: 99.6 GB of 500 GB is 19% free, and "100 GB of
    /// 500 GB" beside it would look like 20%.
    /// <para>
    /// This narrows the gap and doesn't close it. Sizes are whole numbers
    /// from 10 GB up, to keep them easy to read, so right at a limit the two
    /// sizes can still work out a point away from the percent: 100.05 GB of
    /// 500.4 GB is 19% free and shows as "100 GB of 500 GB". The percent is
    /// the number the rule judged. The sizes beside it are there for scale.
    /// </para>
    /// </summary>
    public static string SizeRoundedDown(long bytes) => Size(bytes, Math.Floor);

    private static string Size(long bytes, Func<double, double> round)
    {
        double gb = bytes / Gigabyte;
        if (gb >= 10)
            return round(gb).ToString("0", CultureInfo.InvariantCulture) + " GB";
        if (gb >= 1)
            return (round(gb * 10) / 10).ToString("0.#", CultureInfo.InvariantCulture) + " GB";
        return round(bytes / Megabyte).ToString("0", CultureInfo.InvariantCulture) + " MB";
    }

    /// <summary>"12 days, 4 hours", "5 hours" or "12 minutes". Parts are rounded down.</summary>
    public static string Duration(TimeSpan time)
    {
        if (time.TotalDays >= 1)
        {
            string days = Count(time.Days, "day");
            return time.Hours == 0 ? days : $"{days}, {Count(time.Hours, "hour")}";
        }
        if (time.TotalHours >= 1)
            return Count(time.Hours, "hour");
        return Count(Math.Max(0, time.Minutes), "minute");
    }

    /// <summary>
    /// "23 ms", "1 second" or "1.8 seconds", for times too short for
    /// <see cref="Duration"/>. Seconds are rounded up to a tenth, so a time
    /// over a limit of 1 second never shows as "1 second".
    /// </summary>
    public static string ShortTime(TimeSpan time)
    {
        if (time.TotalSeconds < 1)
            return Math.Max(1, (int)Math.Round(time.TotalMilliseconds)).ToString(CultureInfo.InvariantCulture) + " ms";

        const long TicksPerTenth = TimeSpan.TicksPerSecond / 10;
        long tenths = (time.Ticks + TicksPerTenth - 1) / TicksPerTenth;
        string number = (tenths / 10m).ToString("0.#", CultureInfo.InvariantCulture);
        return number + (tenths == 10 ? " second" : " seconds");
    }

    /// <summary>A date and time that reads the same in every region: "2026-12-21 14:03".</summary>
    public static string Moment(DateTime time) =>
        time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>"1 day" or "3 days".</summary>
    public static string Count(int number, string noun) =>
        number.ToString(CultureInfo.InvariantCulture) + " " + noun + (number == 1 ? "" : "s");
}
