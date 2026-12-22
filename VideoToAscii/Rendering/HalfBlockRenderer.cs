using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class HalfBlockRenderer : IFrameRenderer
{
    private const char UpperHalfBlock = '▀';
    private const int PixelsPerRow = 2;

    public string Name => "half-block";

    public CellColors Colors => CellColors.Foreground | CellColors.Background;

    public PixelSize PixelsFor(CellSize cells) => new(cells.Columns, cells.Rows * PixelsPerRow);

    public CellSize CellsFor(PixelSize pixels) => new(pixels.Width, (pixels.Height + 1) / PixelsPerRow);

    public void Render(ReadOnlySpan<byte> rgbPixels, AsciiFrame frame)
    {
        var stride = frame.Size.Columns * PixelSize.BytesPerPixel;

        for (var row = 0; row < frame.Size.Rows; row++)
        {
            var upperPixels = rgbPixels.Slice(row * PixelsPerRow * stride, stride);
            var lowerPixels = rgbPixels.Slice(((row * PixelsPerRow) + 1) * stride, stride);
            var cells = frame.Cells.AsSpan(row * frame.Size.Columns, frame.Size.Columns);

            for (var column = 0; column < cells.Length; column++)
                cells[column] = new Cell(UpperHalfBlock, PixelAt(upperPixels, column), PixelAt(lowerPixels, column));
        }
    }

    private static Color PixelAt(ReadOnlySpan<byte> rgbPixels, int column)
    {
        var offset = column * PixelSize.BytesPerPixel;
        return new Color(rgbPixels[offset], rgbPixels[offset + 1], rgbPixels[offset + 2]);
    }
}
