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
