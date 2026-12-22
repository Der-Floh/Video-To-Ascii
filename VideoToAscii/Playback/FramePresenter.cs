using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal sealed class FramePresenter(IFrameSource source, FrameDisplay display, PlaybackStatistics statistics, TimeSpan start)
{
    private AsciiFrame? _next;

    public bool HasShownFrame { get; private set; }

    public TimeSpan ShownUntil { get; private set; } = start;

    public TimeSpan? NextFrameAt => PeekNext()?.Timestamp;

    public void ShowDueFrame(IPlaybackClock clock)
    {
        AsciiFrame? due = null;

        while (PeekNext() is { } next && next.Timestamp <= clock.Position)
        {
            if (due is not null)
            {
                statistics.RecordDroppedFrame();
                source.Recycle(due);
            }

            due = next;
            _next = null;
        }

        if (due is null)
            return;

        var byteCount = display.Show(due);
        statistics.RecordShownFrame(clock.Position - due.Timestamp, byteCount);

        HasShownFrame = true;
        ShownUntil = due.Timestamp + display.FrameDuration;
        source.Recycle(due);
    }

    private AsciiFrame? PeekNext()
    {
        if (_next is null && source.TryTake(out var frame))
            _next = frame;

        return _next;
    }
}
