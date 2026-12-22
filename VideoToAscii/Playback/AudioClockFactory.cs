using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class AudioClockFactory(
    IMediaRepository repository, IAudioOutputFactory outputs, TimeProvider time, VolumeControl volume, MediaInfo media, AudioStreamInfo stream)
    : IPlaybackClockFactory
{
    private const int EndOfSound = 0;

    private bool _hasSoundDevice = true;

    public string? Problem { get; private set; }

    public IPlaybackClock CreateAt(TimeSpan position)
    {
        if (!_hasSoundDevice)
            return new SystemClock(time, position);

        var samples = repository.OpenPcmSamples(media, stream, position);
        if (outputs.TryOpen(buffer => ReadAudibleSamples(samples, buffer)) is { } output)
            return new AudioClock(samples, output, time, position, () => Problem = "The sound stopped because the sound device no longer responded.");

        samples.Dispose();
        _hasSoundDevice = false;
        Problem = "Played without sound because no sound device was found.";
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
        catch (VideoToAsciiException exception)
        {
            Problem = $"The sound could not be played completely: {exception.Message}";
            return EndOfSound;
        }
    }
}
