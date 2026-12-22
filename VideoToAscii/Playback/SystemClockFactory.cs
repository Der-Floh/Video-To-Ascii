namespace VideoToAscii.Playback;

internal sealed class SystemClockFactory(TimeProvider time) : IPlaybackClockFactory
{
    public IPlaybackClock CreateAt(TimeSpan position) => new SystemClock(time, position);
}
