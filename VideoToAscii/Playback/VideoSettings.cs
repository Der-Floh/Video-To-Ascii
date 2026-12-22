using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed record VideoSettings(
    MediaInfo Media,
    IFrameRenderer Renderer,
    FrameRate FrameRate,
    TimeSpan Buffer,
    CellSize? MaximumSize,
    int ReservedRows,
    bool UseHardwareDecoding)
{
    public int BufferedFrames => Math.Max(2, (int)Math.Ceiling(Buffer / FrameRate.FrameDuration));

    public FrameLayout LayoutFor(CellSize terminalSize)
    {
        var maximum = MaximumSize ?? terminalSize;
        var available = new CellSize(
            Math.Min(terminalSize.Columns, maximum.Columns),
            Math.Min(terminalSize.Rows - ReservedRows, maximum.Rows));

        return FrameLayout.Fit(Media.Video.AspectRatio, available, Renderer);
    }
}
