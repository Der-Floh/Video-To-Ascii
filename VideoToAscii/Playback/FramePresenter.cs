using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal sealed class FramePresenter(IFrameSource source, FrameDisplay display, PlaybackStatistics statistics, TimeSpan start)
{
    private AsciiFrame? _next;

    public bool HasShownFrame { get; private set; }

    public TimeSpan ShownUntil { get; private set; } = start;

    public TimeSpan? NextFrameAt => PeekNext()?.Timestamp;

    public void ShowDueFrame(TimeSpan position)
    {
        AsciiFrame? due = null;

        while (PeekNext() is { } next && next.Timestamp <= position)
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

        var displayed = display.Show(due);
        TimeSpan? delay = HasShownFrame ? position - due.Timestamp + displayed.WriteDuration : null;
        statistics.RecordShownFrame(displayed.ByteCount, delay);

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
