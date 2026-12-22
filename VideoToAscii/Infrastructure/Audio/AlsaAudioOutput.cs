using System.Diagnostics;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Audio;

internal sealed class AlsaAudioOutput : IAudioOutput
{
    private static readonly TimeSpan Latency = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan PeriodDuration = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan LongestShutdown = TimeSpan.FromSeconds(1);

    private readonly nint _device;
    private readonly AudioSampleReader _readSamples;
    private readonly Thread _feeder;
    private readonly ManualResetEventSlim _playing = new();
    private readonly Lock _measurementGate = new();
    private readonly byte[] _period = new byte[AudioFormat.BytesPerSecond / 100];

    private long _writtenFrames;
    private TimeSpan _measuredWritten;
    private TimeSpan _measuredPlayed;
    private long _measuredAt;
    private volatile bool _hasEnded;
    private volatile bool _hasFailed;
    private volatile bool _isDisposed;

    private AlsaAudioOutput(nint device, AudioSampleReader readSamples)
    {
        _device = device;
        _readSamples = readSamples;
        _feeder = new Thread(Feed) { IsBackground = true, Name = "ALSA playback", Priority = ThreadPriority.AboveNormal };
        _feeder.Start();
    }

    public TimeSpan Played
    {
        get
        {
            lock (_measurementGate)
            {
                if (_measuredPlayed <= TimeSpan.Zero)
                    return TimeSpan.Zero;

                var played = _measuredPlayed + Stopwatch.GetElapsedTime(_measuredAt);
                return played < _measuredWritten ? played : _measuredWritten;
            }
        }
    }

    public bool HasEnded => _hasEnded;

    public bool HasFailed => _hasFailed;

    public void Play() => _playing.Set();

    public void Pause() => _playing.Reset();

    public void Dispose()
    {
        _isDisposed = true;
        _playing.Set();

        if (_feeder.Join(LongestShutdown))
            _playing.Dispose();
    }

    private void Feed()
    {
        try
        {
            while (WaitUntilPlaying() && _readSamples(_period) is > 0 and var byteCount && Write(_period.AsSpan(0, byteCount)))
                MeasurePlayed();

            PlayRemainder();
        }
        finally
        {
            _hasEnded = true;
            AlsaLibrary.Drop(_device);
            AlsaLibrary.Close(_device);
        }
    }

    private bool WaitUntilPlaying()
    {
        _playing.Wait();
        return !_isDisposed;
    }

    private void PlayRemainder()
    {
        var samplesEnd = _writtenFrames;
        Array.Clear(_period);

        for (var padding = TimeSpan.Zero; padding < Latency && !_isDisposed; padding += PeriodDuration)
            Write(_period);

        while (!_isDisposed && MeasurePlayed() < samplesEnd)
            Thread.Sleep(PeriodDuration);
    }

    private bool Write(ReadOnlySpan<byte> samples)
    {
        while (samples.Length > 0 && !_isDisposed)
        {
            var frames = AlsaLibrary.Write(_device, samples, (nuint)(samples.Length / AudioFormat.BytesPerFrame));
            if (frames >= 0)
            {
                _writtenFrames += frames;
                samples = samples[((int)frames * AudioFormat.BytesPerFrame)..];
            }
            else if (AlsaLibrary.Recover(_device, (int)frames, silent: 1) < 0)
            {
                _hasFailed = true;
                return false;
            }
        }

        return true;
    }

    private long MeasurePlayed()
    {
        var hasPendingFrames = AlsaLibrary.GetDelay(_device, out var pendingFrames) == 0;
        var playedFrames = _writtenFrames - (hasPendingFrames ? pendingFrames : 0);

        lock (_measurementGate)
        {
            _measuredWritten = AudioFormat.DurationOf(_writtenFrames * AudioFormat.BytesPerFrame);
            _measuredPlayed = AudioFormat.DurationOf(playedFrames * AudioFormat.BytesPerFrame);
            _measuredAt = Stopwatch.GetTimestamp();
        }

        return playedFrames;
    }

    public sealed class Factory : IAudioOutputFactory
    {
        public IAudioOutput? TryOpen(AudioSampleReader readSamples) =>
            AlsaLibrary.TryOpenDefaultDevice(Latency, out var device) ? new AlsaAudioOutput(device, readSamples) : null;
    }
}
