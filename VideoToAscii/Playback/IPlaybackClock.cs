namespace VideoToAscii.Playback;

internal interface IPlaybackClock : IDisposable
{
    TimeSpan Position { get; }

    bool HasSoundLeft { get; }

    void Resume();

    void Pause();
}
