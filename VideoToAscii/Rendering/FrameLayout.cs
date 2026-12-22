using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed record FrameLayout(PixelSize Pixels, CellSize Cells, int Left, int Top)
{
    public static FrameLayout Fit(double aspectRatio, CellSize available, IFrameRenderer renderer)
    {
        var limit = renderer.PixelsFor(available);
        var cells = renderer.CellsFor(new PixelSize(
            RoundToPixels(Math.Min(limit.Width, limit.Height * aspectRatio)),
            RoundToPixels(Math.Min(limit.Height, limit.Width / aspectRatio))));

        return new FrameLayout(
            renderer.PixelsFor(cells),
            cells,
            Math.Max(0, (available.Columns - cells.Columns) / 2),
            Math.Max(0, (available.Rows - cells.Rows) / 2));
    }

    private static int RoundToPixels(double length) => Math.Max(1, (int)Math.Round(length));
}
