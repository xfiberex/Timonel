using Timonel.Core.Navigation;
using Timonel.Core.Windowing;

namespace Timonel.Tests;

public class ShellTests
{
    [Fact]
    public void Sections_HaveUniqueIdsAndCompleteText()
    {
        Assert.Equal(Sections.All.Count, Sections.All.Select(s => s.Id).Distinct().Count());
        Assert.All(Sections.All, s =>
        {
            Assert.NotEmpty(s.Title);
            Assert.NotEmpty(s.Description);
            Assert.Single(s.Glyph);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("no-existe")]
    public void Find_UnknownSection_FallsBackToHome(string? id) => Assert.Same(Sections.Home, Sections.Find(id));

    [Fact]
    public void Window_LargerThanTheScreen_IsShrunkAndCentered()
    {
        WindowBounds bounds = WindowSizing.ComputeSizeAndCenter(1120, 740, 1.5, 0, 0, 1366, 720, 16);

        Assert.Equal(new WindowBounds(12, 12, 1342, 696), bounds);
    }

    [Fact]
    public void MinimumSize_NeverBlocksSnappingToHalfTheScreen()
    {
        (int width, int height) = WindowSizing.ScaleMinSize(500, 400, 2, 1366, 720, 16);

        Assert.Equal((683, 360), (width, height));
    }
}
