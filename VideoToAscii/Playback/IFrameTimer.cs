namespace VideoToAscii.Playback;

internal interface IFrameTimer
{
    void Wait(TimeSpan duration);
}
