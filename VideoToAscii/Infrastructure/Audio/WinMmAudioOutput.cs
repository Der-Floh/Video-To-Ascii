using System.Runtime.Versioning;

using NAudio;
using NAudio.Wave;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Audio;

[SupportedOSPlatform("windows")]
internal sealed class WinMmAudioOutput : IAudioOutput
{
    private readonly WaveOut _device = new() { BufferMilliseconds = 50, NumberOfBuffers = 3 };
    private readonly WrappingCounter _playedBytes = new();
    private volatile bool _hasEnded;

    private WinMmAudioOutput(AudioSampleReader readSamples)
    {
        _device.PlaybackStopped += (_, _) => _hasEnded = true;
        _device.Init(new SampleProvider(readSamples));
    }

    public TimeSpan Played
    {
        get
        {
            try
            {
                _playedBytes.Update(_device.GetPosition());
            }
            catch (MmException)
            {
                _hasEnded = true;
            }

            return AudioFormat.DurationOf(_playedBytes.Total);
        }
    }

    public bool HasEnded => _hasEnded;

    public void Play() => _device.Play();

    public void Pause() => _device.Pause();

    public void Dispose() => _device.Dispose();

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
