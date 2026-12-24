using PcHealth.Core;

namespace PcHealth.Tests;

public sealed class FormatTests
{
    private const long Mb = 1024L * 1024;
    private const long Gb = 1024 * Mb;

    [Theory]
    [InlineData(237 * Gb, "237 GB")]
    [InlineData(10 * Gb, "10 GB")]
    [InlineData(7 * Gb + 614 * Mb, "7.6 GB")]
    [InlineData(2 * Gb, "2 GB")]
    [InlineData(512 * Mb, "512 MB")]
    [InlineData(0, "0 MB")]
    public void Size_picks_a_readable_unit(long bytes, string expected)
    {
        Assert.Equal(expected, Format.Size(bytes));
    }

    [Theory]
    [InlineData(99 * Gb + 614 * Mb, "100 GB", "99 GB")]
    [InlineData(7 * Gb + 614 * Mb, "7.6 GB", "7.5 GB")]
    [InlineData(511 * Mb + 900 * 1024, "512 MB", "511 MB")]
    [InlineData(20 * Gb, "20 GB", "20 GB")]
    public void Size_can_be_rounded_down(long bytes, string nearest, string roundedDown)
    {
        Assert.Equal(nearest, Format.Size(bytes));
        Assert.Equal(roundedDown, Format.SizeRoundedDown(bytes));
    }

    [Theory]
    [InlineData(0, "1 ms")]
    [InlineData(23, "23 ms")]
    [InlineData(999, "999 ms")]
    [InlineData(1000, "1 second")]
    [InlineData(1001, "1.1 seconds")]
    [InlineData(1800, "1.8 seconds")]
    [InlineData(2000, "2 seconds")]
    [InlineData(2950, "3 seconds")]
    public void Short_time_is_in_milliseconds_or_in_seconds_rounded_up(int milliseconds, string expected)
    {
        Assert.Equal(expected, Format.ShortTime(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void Size_uses_a_decimal_point_whatever_the_region()
    {
        var before = Thread.CurrentThread.CurrentCulture;
        try
        {
            // Croatian writes decimals with a comma.
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("hr-HR");
            Assert.Equal("7.5 GB", Format.Size(7 * Gb + 512 * Mb));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = before;
        }
    }
}
