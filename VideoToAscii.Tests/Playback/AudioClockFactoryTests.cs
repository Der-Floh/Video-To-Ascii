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
        Assert.False(factory.HasSoundDevice);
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
    public void Position_counter_survives_an_overflow()
    {
        var counter = new WrappingCounter();

        foreach (var reading in new long[] { 100, uint.MaxValue - 50, 30 })
            counter.Update(reading);

        Assert.InRange(counter.Total, uint.MaxValue - 50L, uint.MaxValue + 31L);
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
