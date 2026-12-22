namespace VideoToAscii.Playback;

internal interface IPlaybackClockFactory
{
    IPlaybackClock CreateAt(TimeSpan position);
}
