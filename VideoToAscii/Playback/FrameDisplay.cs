using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class FrameDisplay(
    ITerminal terminal, FrameLayout layout, CellColors colors, TimeSpan frameDuration, TimeProvider time)
{
    private readonly AnsiFrameEncoder _encoder = new(layout, colors);
    private readonly AdaptiveTolerance _tolerance = new(frameDuration);

    public FrameLayout Layout => layout;

    public TimeSpan FrameDuration => frameDuration;

    public DisplayedFrame Show(AsciiFrame frame)
    {
        var output = _encoder.EncodeChanges(frame, _tolerance.Value);

        var startedAt = time.GetTimestamp();
        terminal.Write(output);
        var writeDuration = time.GetElapsedTime(startedAt);

        _tolerance.Record(writeDuration);
        return new DisplayedFrame(output.Length, writeDuration);
    }
}

internal readonly record struct DisplayedFrame(int ByteCount, TimeSpan WriteDuration);
