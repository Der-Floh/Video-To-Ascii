using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Tests.Rendering;

public sealed class FrameRendererTests
{
    [Theory]
    [InlineData(255)]
    [InlineData(128)]
    [InlineData(1)]
    [InlineData(0)]
    public void Grey_stays_grey(byte shade)
    {
        var grey = new Color(shade, shade, shade);

        Assert.Equal(grey, RenderPixel(new FilledAsciiRenderer(), grey).Foreground);
        Assert.Equal(grey, RenderPixel(new AsciiColorRenderer(), grey).Foreground);
    }

    [Fact]
    public void Colors_are_intensified()
    {
        Assert.Equal(new Color(210, 134, 77), RenderPixel(new FilledAsciiRenderer(), new Color(210, 170, 140)).Foreground);
        Assert.Equal(new Color(200, 0, 0), RenderPixel(new FilledAsciiRenderer(), new Color(200, 10, 10)).Foreground);
    }

    [Theory]
    [InlineData(0, '░', '.', ' ')]
    [InlineData(100, '▒', '*', ':')]
    [InlineData(200, '▓', 's', 'e')]
    [InlineData(255, '█', '◍', '8')]
    public void Brighter_pixels_use_denser_glyphs(byte shade, char filled, char colored, char plain)
    {
        var pixel = new Color(shade, shade, shade);

        Assert.Equal(filled, RenderPixel(new FilledAsciiRenderer(), pixel).Glyph);
        Assert.Equal(colored, RenderPixel(new AsciiColorRenderer(), pixel).Glyph);
        Assert.Equal(plain, RenderPixel(new JustAsciiRenderer(), pixel).Glyph);
    }

    [Fact]
    public void Glyph_pixels_are_two_columns_wide()
    {
        var frame = new AsciiFrame(new CellSize(4, 1));

        new FilledAsciiRenderer().Render([255, 255, 255, 0, 0, 0], frame);

        Assert.Equal("██░░", new string([.. frame.Cells.Select(cell => cell.Glyph)]));
    }

    [Fact]
    public void Half_blocks_show_two_pixels_per_cell()
    {
        var frame = new AsciiFrame(new CellSize(2, 1));

        new HalfBlockRenderer().Render([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], frame);

        Assert.Equal(new Cell('▀', new Color(1, 2, 3), new Color(7, 8, 9)), frame.Cells[0]);
        Assert.Equal(new Cell('▀', new Color(4, 5, 6), new Color(10, 11, 12)), frame.Cells[1]);
    }

    [Theory]
    [InlineData("filled-ascii", 120, 30, 53, 30, 107, 30)]
    [InlineData("filled-ascii", 80, 60, 40, 22, 80, 22)]
    [InlineData("half-block", 120, 30, 107, 60, 107, 30)]
    [InlineData("half-block", 80, 60, 80, 46, 80, 23)]
    public void Layout_keeps_the_aspect_ratio_and_centers(
        string strategy, int columns, int rows, int pixelWidth, int pixelHeight, int cellColumns, int cellRows)
    {
        IFrameRenderer renderer = strategy == "half-block" ? new HalfBlockRenderer() : new FilledAsciiRenderer();

        var layout = FrameLayout.Fit(16 / 9.0, new CellSize(columns, rows), renderer);

        Assert.InRange(layout.Pixels.Width, pixelWidth - 1, pixelWidth + 1);
        Assert.InRange(layout.Pixels.Height, pixelHeight - 1, pixelHeight + 1);
        Assert.InRange(layout.Cells.Columns, cellColumns - 1, cellColumns + 1);
        Assert.InRange(layout.Cells.Rows, cellRows - 1, cellRows + 1);
        Assert.Equal((columns - layout.Cells.Columns) / 2, layout.Left);
        Assert.Equal((rows - layout.Cells.Rows) / 2, layout.Top);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(1000, 1)]
    public void Tiny_terminals_still_get_a_picture(int columns, int rows)
    {
        foreach (IFrameRenderer renderer in new IFrameRenderer[] { new FilledAsciiRenderer(), new HalfBlockRenderer() })
        {
            var layout = FrameLayout.Fit(16 / 9.0, new CellSize(columns, rows), renderer);
            renderer.Render(new byte[layout.Pixels.ByteCount], new AsciiFrame(layout.Cells));
        }
    }

    private static Cell RenderPixel(IFrameRenderer renderer, Color pixel)
    {
        var frame = new AsciiFrame(renderer.CellsFor(new PixelSize(1, 1)));
        renderer.Render([pixel.Red, pixel.Green, pixel.Blue], frame);
        return frame.Cells[0];
    }
}
