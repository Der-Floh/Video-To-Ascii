using System.Runtime.InteropServices;

using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class AudioClockFactoryTests
{
    private static readonly AudioStreamInfo Stream = new(1, "eng", true);

    private readonly FakeMediaRepository _repository = new(_ => throw new NotSupportedException());

    [Fact]
    public void Falls_back_to_silence_without_a_sound_device()
    {
        var factory = CreateFactory(new FakeOutputs { HasDevice = false });

        using var clock = factory.CreateAt(TimeSpan.FromSeconds(4));

        Assert.IsType<SystemClock>(clock);
        Assert.Equal(TimeSpan.FromSeconds(4), clock.Position);
        Assert.Contains("no sound device", factory.Problem);
        Assert.True(_repository.AudioStreams.Single().IsDisposed);
    }

    [Fact]
    public void Applies_the_volume_and_always_fills_the_buffer()
    {
        var outputs = new FakeOutputs();
        var volume = new VolumeControl(100);
        using var clock = CreateFactory(outputs, volume).CreateAt(TimeSpan.Zero);
        volume.ToggleMute();

        var buffer = new byte[1000];
        buffer.AsSpan().Fill(77);

        Assert.Equal(buffer.Length, outputs.ReadSamples!(buffer));
        Assert.All(buffer, sample => Assert.Equal(0, sample));
    }

    [Theory]
    [InlineData(100, 10_000)]
    [InlineData(50, 1_250)]
    [InlineData(0, 0)]
    public void Volume_follows_human_hearing(int level, short expected)
    {
        short[] samples = [10_000, -10_000];

        new VolumeControl(level).ApplyTo(MemoryMarshal.AsBytes(samples.AsSpan()));

        Assert.Equal([expected, (short)-expected], samples);
    }

    [Fact]
    public void Volume_stays_in_range_and_unmutes_when_changed()
    {
        var volume = new VolumeControl(95);
        volume.ToggleMute();

        volume.ChangeBy(10);
        Assert.Equal(100, volume.Level);
        Assert.False(volume.IsMuted);

        volume.ChangeBy(-250);
        Assert.Equal(0, volume.Level);
    }

    [Fact]
    public void Reports_sound_that_cannot_be_decoded_and_ends_it()
    {
        var outputs = new FakeOutputs();
        _repository.AudioFailure = new VideoToAsciiException("unknown codec");
        var factory = CreateFactory(outputs);
        using var clock = factory.CreateAt(TimeSpan.Zero);

        Assert.Equal(0, outputs.ReadSamples!(new byte[100]));
        Assert.Contains("unknown codec", factory.Problem);
    }

    [Theory]
    [InlineData(new uint[] { 1000, 5000 }, 5000)]
    [InlineData(new uint[] { 100, 1_000_000_000, 2_500_000_000, 4_000_000_000, 32 }, 4_294_967_328)]
    [InlineData(new uint[] { 90_000_000, 89_999_000, 90_002_000 }, 90_002_000)]
    [InlineData(new uint[] { 90_000_000, 0, 5000 }, 90_005_000)]
    public void Position_counter_copes_with_overflow_corrections_and_device_restarts(uint[] readings, long expectedTotal)
    {
        var counter = new PositionCounter();

        foreach (var reading in readings)
            counter.Update(reading);

        Assert.Equal(expectedTotal, counter.Total);
    }

    private AudioClockFactory CreateFactory(FakeOutputs outputs, VolumeControl? volume = null) =>
        new(_repository, outputs, new FakeTimeProvider(), volume ?? new VolumeControl(100), FakeMediaRepository.Media, Stream);

    private sealed class FakeOutputs : IAudioOutputFactory
    {
        public bool HasDevice { get; init; } = true;

        public AudioSampleReader? ReadSamples { get; private set; }

        public IAudioOutput? TryOpen(AudioSampleReader readSamples)
        {
            ReadSamples = readSamples;
            return HasDevice ? new FakeAudioOutput() : null;
        }
    }
}
