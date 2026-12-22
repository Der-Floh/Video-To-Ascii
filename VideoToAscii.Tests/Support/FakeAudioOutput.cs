using VideoToAscii.Infrastructure.Audio;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeAudioOutput : IAudioOutput
{
    public TimeSpan Played { get; set; }

    public bool HasEnded { get; set; }

    public bool HasFailed { get; set; }

    public bool IsPlaying { get; private set; }

    public bool IsDisposed { get; private set; }

    public void Play() => IsPlaying = true;

    public void Pause() => IsPlaying = false;

    public void Dispose() => IsDisposed = true;
}
