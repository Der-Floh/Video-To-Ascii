namespace VideoToAscii.Playback;

internal interface IPlaybackClock : IDisposable
{
    TimeSpan Position { get; }

    void Resume();

    void Pause();
}
