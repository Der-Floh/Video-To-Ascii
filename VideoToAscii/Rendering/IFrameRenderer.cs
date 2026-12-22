using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal interface IFrameRenderer
{
    string Name { get; }

    CellColors Colors { get; }

    PixelSize PixelsFor(CellSize cells);

    CellSize CellsFor(PixelSize pixels);

    void Render(ReadOnlySpan<byte> rgbPixels, AsciiFrame frame);
}
