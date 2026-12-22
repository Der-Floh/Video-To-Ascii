using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class AudioClockFactory(
    IMediaRepository repository, IAudioOutputFactory outputs, TimeProvider time, VolumeControl volume, MediaInfo media, AudioStreamInfo stream)
    : IPlaybackClockFactory
{
    private const int EndOfSound = 0;

    public bool HasSoundDevice { get; private set; } = true;

    public IPlaybackClock CreateAt(TimeSpan position)
    {
        if (!HasSoundDevice)
            return new SystemClock(time, position);

        var samples = repository.OpenPcmSamples(media, stream, position);
        if (outputs.TryOpen(buffer => ReadAudibleSamples(samples, buffer)) is { } output)
            return new AudioClock(samples, output, time, position);

        samples.Dispose();
        HasSoundDevice = false;
        return new SystemClock(time, position);
    }

    private int ReadAudibleSamples(IMediaStream samples, Span<byte> buffer)
    {
        try
        {
            var byteCount = samples.ReadUntilFull(buffer);
            volume.ApplyTo(buffer[..byteCount]);
            return byteCount;
        }
        catch (VideoToAsciiException)
        {
            return EndOfSound;
        }
    }
}
