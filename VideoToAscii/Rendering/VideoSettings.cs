using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed record VideoSettings(MediaInfo Media, IFrameRenderer Renderer, FrameRate FrameRate, bool UseHardwareDecoding)
{
    public TimeSpan Buffer { get; init; } = TimeSpan.FromSeconds(1);

    public CellSize? MaximumSize { get; init; }

    public int ReservedRows { get; init; }

    public int MaximumColors { get; init; }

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
