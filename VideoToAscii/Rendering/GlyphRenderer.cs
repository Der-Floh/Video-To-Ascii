using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal abstract class GlyphRenderer : IFrameRenderer
{
    private const int ColumnsPerPixel = 2;
    private const int BrightnessLevels = 256;

    private readonly char[] _glyphByBrightness;

    protected GlyphRenderer(string name, string glyphsFromDarkToBright, CellColors colors)
    {
        Name = name;
        Colors = colors;
        _glyphByBrightness =
        [
            .. Enumerable.Range(0, BrightnessLevels)
                .Select(brightness => glyphsFromDarkToBright[(glyphsFromDarkToBright.Length - 1) * brightness / (BrightnessLevels - 1)]),
        ];
    }

    public string Name { get; }

    public CellColors Colors { get; }

    public PixelSize PixelsFor(CellSize cells) => new(cells.Columns / ColumnsPerPixel, cells.Rows);

    public CellSize CellsFor(PixelSize pixels) => new(pixels.Width * ColumnsPerPixel, pixels.Height);

    public void Render(ReadOnlySpan<byte> rgbPixels, AsciiFrame frame)
    {
        var cells = frame.Cells.AsSpan();

        for (int offset = 0, column = 0; column < cells.Length; offset += PixelSize.BytesPerPixel, column += ColumnsPerPixel)
        {
            var pixel = new Color(rgbPixels[offset], rgbPixels[offset + 1], rgbPixels[offset + 2]);
            cells.Slice(column, ColumnsPerPixel).Fill(new Cell(_glyphByBrightness[BrightnessOf(pixel)], ColorOf(pixel)));
        }
    }

    protected abstract int BrightnessOf(Color pixel);

    protected abstract Color ColorOf(Color pixel);
}
