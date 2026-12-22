namespace VideoToAscii.Infrastructure.Audio;

internal interface IAudioOutput : IDisposable
{
    TimeSpan Played { get; }

    bool HasEnded { get; }

    void Play();

    void Pause();
}
