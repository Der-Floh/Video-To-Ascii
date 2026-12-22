namespace VideoToAscii.Playback;

internal sealed class PlaybackStatistics
{
    private const double Smoothing = 0.1;

    public int ShownFrames { get; private set; }

    public int DroppedFrames { get; private set; }

    public long BytesWritten { get; private set; }

    public TimeSpan AverageDelay { get; private set; }

    public void RecordShownFrame(TimeSpan delay, int byteCount)
    {
        AverageDelay = ShownFrames == 0 ? delay : AverageDelay + (Smoothing * (delay - AverageDelay));
        ShownFrames++;
        BytesWritten += byteCount;
    }

    public void RecordDroppedFrame() => DroppedFrames++;
}
