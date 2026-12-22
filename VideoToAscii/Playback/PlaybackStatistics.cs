namespace VideoToAscii.Playback;

internal sealed class PlaybackStatistics
{
    private const double Smoothing = 0.1;

    private TimeSpan _totalDelay;

    public int ShownFrames { get; private set; }

    public int DroppedFrames { get; private set; }

    public long BytesWritten { get; private set; }

    public TimeSpan RecentDelay { get; private set; }

    public TimeSpan LongestDelay { get; private set; }

    public TimeSpan AverageDelay => ShownFrames == 0 ? TimeSpan.Zero : _totalDelay / ShownFrames;

    public double AverageKibibytesPerFrame => ShownFrames == 0 ? 0 : BytesWritten / 1024.0 / ShownFrames;

    public void RecordShownFrame(TimeSpan delay, int byteCount)
    {
        RecentDelay = ShownFrames == 0 ? delay : RecentDelay + (Smoothing * (delay - RecentDelay));
        LongestDelay = delay > LongestDelay ? delay : LongestDelay;
        _totalDelay += delay;
        ShownFrames++;
        BytesWritten += byteCount;
    }

    public void RecordDroppedFrame() => DroppedFrames++;
}
