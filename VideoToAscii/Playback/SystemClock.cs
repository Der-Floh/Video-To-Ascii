namespace VideoToAscii.Playback;

internal sealed class SystemClock(TimeProvider time, TimeSpan start) : IPlaybackClock
{
    private TimeSpan _pausedAt = start;
    private long? _resumedAt;

    public TimeSpan Position => _resumedAt is { } resumedAt ? _pausedAt + time.GetElapsedTime(resumedAt) : _pausedAt;

    public bool HasSoundLeft => false;

    public void Resume() => _resumedAt ??= time.GetTimestamp();

    public void Pause()
    {
        _pausedAt = Position;
        _resumedAt = null;
    }

    public void Dispose()
    {
    }
}
