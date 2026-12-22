using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Rendering;

public sealed class ColorLimiterTests
{
    private const CellColors BothColors = CellColors.Foreground | CellColors.Background;

    private static readonly CellSize Size = new(60, 20);

    private readonly Random _random = new(5);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(16)]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(1000)]
    public void Screen_never_shows_more_colors_than_allowed_not_even_after_seeking(int maximumColors)
    {
        var screen = new VirtualScreen(Size);
        var encoder = new AnsiFrameEncoder(new FrameLayout(new PixelSize(60, 40), Size, Left: 0, Top: 0), BothColors);

        for (var seek = 0; seek < 4; seek++)
        {
            var limiter = new ColorLimiter(maximumColors, BothColors);

            for (var iteration = 0; iteration < 6; iteration++)
            {
                var frame = iteration == 3 ? Frames.Random(Size, _random) : CreateGradient(iteration + seek, noise: 3);
                limiter.Limit(frame);
                screen.Write(encoder.EncodeChanges(frame, tolerance: AdaptiveTolerance.Maximum));

                Assert.InRange(CountColorsOn(screen), 1, maximumColors);
            }
        }
    }

    [Fact]
    public void Leaves_pictures_with_few_colors_practically_unchanged()
    {
        Color[] flag = [new(0, 0, 0), new(221, 0, 0), new(255, 206, 0)];
        var frame = CreateFrame((column, row) => flag[row * flag.Length / Size.Rows]);
        var original = CopyOf(frame);

        new ColorLimiter(16, BothColors).Limit(frame);

        AssertSimilar(original, frame, tolerance: 3);
    }

    [Fact]
    public void A_still_picture_stays_still_despite_noise()
    {
        var limiter = new ColorLimiter(16, BothColors);
        var previous = CreateGradient(0);
        limiter.Limit(previous);

        for (var iteration = 0; iteration < 10; iteration++)
        {
            var frame = CreateGradient(0, noise: 3);
            limiter.Limit(frame);

            var changedCells = frame.Cells.Zip(previous.Cells).Count(pair => pair.First != pair.Second);
            Assert.InRange(changedCells, 0, Size.CellCount / 50);
            previous = frame;
        }
    }

    [Fact]
    public void Switches_to_the_colors_of_a_new_scene_at_once()
    {
        var limiter = new ColorLimiter(4, BothColors);
        limiter.Limit(CreateFrame((column, row) => new Color((byte)(150 + column), 20, 20)));

        var blueScene = CreateFrame((column, row) => new Color(20, 20, (byte)(150 + column)));
        var original = CopyOf(blueScene);
        limiter.Limit(blueScene);

        AssertSimilar(original, blueScene, tolerance: 12);
    }

    [Fact]
    public void Only_touches_the_colors_that_are_shown()
    {
        var frame = Frames.Random(Size, _random);
        var original = CopyOf(frame);

        new ColorLimiter(3, CellColors.Foreground).Limit(frame);

        Assert.InRange(frame.Cells.Select(cell => cell.Foreground).Distinct().Count(), 1, 3);
        Assert.Equal(original.Cells.Select(cell => cell.Background), frame.Cells.Select(cell => cell.Background));
        Assert.Equal(original.Cells.Select(cell => cell.Glyph), frame.Cells.Select(cell => cell.Glyph));
    }

    private static int CountColorsOn(VirtualScreen screen)
    {
        var colors = new HashSet<Color>();
        for (var index = 0; index < Size.CellCount; index++)
        {
            var cell = screen[index % Size.Columns, index / Size.Columns];
            colors.Add(cell.Foreground);
            colors.Add(cell.Background);
        }

        return colors.Count;
    }

    private static void AssertSimilar(AsciiFrame expected, AsciiFrame actual, int tolerance) =>
        Assert.All(expected.Cells.Zip(actual.Cells), pair => Assert.True(pair.First.LooksLike(pair.Second, tolerance), $"{pair}"));

    private static AsciiFrame CopyOf(AsciiFrame frame)
    {
        var copy = new AsciiFrame(frame.Size);
        frame.Cells.CopyTo(copy.Cells, 0);
        return copy;
    }

    private static AsciiFrame CreateFrame(Func<int, int, Color> colorAt)
    {
        var frame = new AsciiFrame(Size);
        for (var index = 0; index < frame.Cells.Length; index++)
        {
            var color = colorAt(index % Size.Columns, index / Size.Columns);
            frame.Cells[index] = new Cell('▀', color, color);
        }

        return frame;
    }

    private AsciiFrame CreateGradient(int offset, int noise = 0) => CreateFrame((column, row) =>
    {
        var brightness = offset + (column * 3) + _random.Next(-noise, noise + 1);
        return new Color((byte)Math.Clamp(brightness, 0, 255), (byte)Math.Clamp(brightness + (row * 2), 0, 255), 90);
    });
}
