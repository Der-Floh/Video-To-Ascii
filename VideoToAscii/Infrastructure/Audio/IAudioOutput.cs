namespace VideoToAscii.Infrastructure.Audio;

internal interface IAudioOutput : IDisposable
{
    TimeSpan Played { get; }

    bool HasEnded { get; }

    bool HasFailed { get; }

    void Play();

    void Pause();
}
