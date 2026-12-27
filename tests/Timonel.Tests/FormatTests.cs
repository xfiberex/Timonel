using System.Globalization;
using Timonel.Core.Text;

namespace Timonel.Tests;

public class FormatTests
{
    private static readonly CultureInfo _spanish = CultureInfo.GetCultureInfo("es-ES");

    [Theory]
    [InlineData(0ul, "0 B")]
    [InlineData(1023ul, "1.023 B")]
    [InlineData(1024ul, "1 KB")]
    [InlineData(1536ul * 1024, "1,5 MB")]
    [InlineData(7730941133ul, "7,2 GB")]
    public void Bytes_UsesBase1024AndTheCulture(ulong bytes, string expected) =>
        Assert.Equal(expected, Format.Bytes(bytes, _spanish));

    [Theory]
    [InlineData(80.6, "81 %")]
    [InlineData(-3, "0 %")]
    [InlineData(140, "100 %")]
    public void Percent_RoundsAndClamps(double value, string expected) =>
        Assert.Equal(expected, Format.Percent(value, _spanish));

    [Theory]
    [InlineData(45, "0 min")]
    [InlineData(8 * 60, "8 min")]
    [InlineData((2 * 60 * 60) + (15 * 60), "2 h 15 min")]
    [InlineData((3 * 24 * 60 * 60) + (4 * 60 * 60), "3 d 4 h")]
    public void Duration_ShowsTheTwoLargestUnits(int seconds, string expected) =>
        Assert.Equal(expected, Format.Duration(TimeSpan.FromSeconds(seconds)));
}
