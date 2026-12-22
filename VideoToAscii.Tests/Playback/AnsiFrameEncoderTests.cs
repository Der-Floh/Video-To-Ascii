using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class AnsiFrameEncoderTests
{
    private const CellColors AllColors = CellColors.Foreground | CellColors.Background;

    private static readonly CellSize Size = new(12, 5);
    private static readonly FrameLayout Layout = new(new PixelSize(12, 10), Size, Left: 3, Top: 2);

    private readonly VirtualScreen _screen = new(new CellSize(20, 10));

    [Fact]
    public void Screen_shows_exactly_the_encoded_frames()
    {
        var random = new Random(42);
        var encoder = new AnsiFrameEncoder(Layout, AllColors);

        for (var iteration = 0; iteration < 20; iteration++)
        {
            var frame = Frames.Random(Size, random);
            _screen.Write(encoder.EncodeChanges(frame, tolerance: 0));
            AssertShows(frame);
        }
    }

    [Fact]
    public void Only_changed_cells_are_written()
    {
        var encoder = new AnsiFrameEncoder(Layout, AllColors);
        var frame = Frames.Random(Size, new Random(1));
        _screen.Write(encoder.EncodeChanges(frame, tolerance: 0));
        var glyphsForFullFrame = _screen.WrittenGlyphs;

        frame.Cells[7] = new Cell('█', new Color(1, 2, 3), new Color(4, 5, 6));
        frame.Cells[9] = new Cell('░', new Color(7, 8, 9), new Color(4, 5, 6));
        _screen.Write(encoder.EncodeChanges(frame, tolerance: 0));

        Assert.Equal(Size.CellCount, glyphsForFullFrame);
        Assert.Equal(2, _screen.WrittenGlyphs - glyphsForFullFrame);
        AssertShows(frame);
    }

    [Fact]
    public void Small_color_differences_never_add_up_beyond_the_tolerance()
    {
        const int tolerance = 5;
        var encoder = new AnsiFrameEncoder(Layout, AllColors);

        for (byte shade = 100; shade < 160; shade++)
        {
            _screen.Write(encoder.EncodeChanges(Frames.Filled(Size, new Cell('█', new Color(shade, shade, shade))), tolerance));
            Assert.InRange(_screen[Layout.Left, Layout.Top].Foreground.Red, shade - tolerance, shade + tolerance);
        }

        Assert.True(_screen.WrittenGlyphs < Size.CellCount * 15);
    }

    [Fact]
    public void Colorless_frames_contain_no_color_codes()
    {
        var encoder = new AnsiFrameEncoder(Layout, CellColors.None);

        var output = encoder.EncodeChanges(Frames.Filled(Size, new Cell('@')), tolerance: 0);

        Assert.DoesNotContain("m", System.Text.Encoding.UTF8.GetString(output));
    }

    private void AssertShows(AsciiFrame frame)
    {
        for (var row = 0; row < frame.Size.Rows; row++)
        {
            for (var column = 0; column < frame.Size.Columns; column++)
                Assert.Equal(frame.Row(row)[column], _screen[Layout.Left + column, Layout.Top + row]);
        }
    }
}
