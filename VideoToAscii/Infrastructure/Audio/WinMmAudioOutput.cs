using System.Runtime.Versioning;

using NAudio;
using NAudio.Wave;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Audio;

[SupportedOSPlatform("windows")]
internal sealed class WinMmAudioOutput : IAudioOutput
{
    private readonly WaveOut _device = new() { BufferMilliseconds = 50, NumberOfBuffers = 3 };
    private readonly PositionCounter _playedBytes = new();
    private volatile bool _hasEnded;
    private volatile bool _hasFailed;

    private WinMmAudioOutput(AudioSampleReader readSamples)
    {
        _device.PlaybackStopped += (_, stopped) =>
        {
            _hasFailed |= stopped.Exception is not null;
            _hasEnded = true;
        };
        _device.Init(new SampleProvider(readSamples));
    }

    public TimeSpan Played
    {
        get
        {
            UseDevice(() => _playedBytes.Update((uint)_device.GetPosition()));
            return AudioFormat.DurationOf(_playedBytes.Total);
        }
    }

    public bool HasEnded => _hasEnded;

    public bool HasFailed => _hasFailed;

    public void Play() => UseDevice(_device.Play);

    public void Pause() => UseDevice(_device.Pause);

    public void Dispose() => UseDevice(_device.Dispose);

    private void UseDevice(Action use)
    {
        try
        {
            use();
        }
        catch (MmException)
        {
            _hasFailed = true;
            _hasEnded = true;
        }
    }

    public sealed class Factory : IAudioOutputFactory
    {
        public IAudioOutput? TryOpen(AudioSampleReader readSamples)
        {
            try
            {
                return new WinMmAudioOutput(readSamples);
            }
            catch (MmException)
            {
                return null;
            }
        }
    }

    private sealed class SampleProvider(AudioSampleReader readSamples) : IWaveProvider
    {
        public WaveFormat WaveFormat { get; } = new(AudioFormat.SampleRate, bits: 16, AudioFormat.Channels);

        public int Read(Span<byte> buffer) => readSamples(buffer);
    }
}
