namespace VideoToAscii.Playback;

internal sealed class PlaybackStatistics
{
    private const double Smoothing = 0.1;

    private TimeSpan _totalDelay;
    private int _measuredDelays;

    public int ShownFrames { get; private set; }

    public int DroppedFrames { get; private set; }

    public long BytesWritten { get; private set; }

    public TimeSpan RecentDelay { get; private set; }

    public TimeSpan LongestDelay { get; private set; }

    public TimeSpan AverageDelay => _measuredDelays == 0 ? TimeSpan.Zero : _totalDelay / _measuredDelays;

    public double AverageKibibytesPerFrame => ShownFrames == 0 ? 0 : BytesWritten / 1024.0 / ShownFrames;

    public void RecordShownFrame(int byteCount, TimeSpan? delay)
    {
        ShownFrames++;
        BytesWritten += byteCount;

        if (delay is { } measuredDelay)
            RecordDelay(measuredDelay);
    }

    public void RecordDroppedFrame() => DroppedFrames++;

    private void RecordDelay(TimeSpan delay)
    {
        RecentDelay = _measuredDelays == 0 ? delay : RecentDelay + (Smoothing * (delay - RecentDelay));
        LongestDelay = delay > LongestDelay ? delay : LongestDelay;
        _totalDelay += delay;
        _measuredDelays++;
    }
}
