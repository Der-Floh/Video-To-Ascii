using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class TimingTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void System_clock_only_runs_while_resumed()
    {
        var clock = new SystemClock(_time, TimeSpan.FromSeconds(5));

        Advance(1);
        Assert.Equal(5, clock.Position.TotalSeconds);

        clock.Resume();
        Advance(2);
        Assert.Equal(7, clock.Position.TotalSeconds);

        clock.Pause();
        Advance(4);
        Assert.Equal(7, clock.Position.TotalSeconds);

        clock.Resume();
        Advance(1);
        Assert.Equal(8, clock.Position.TotalSeconds);
    }

    [Fact]
    public void Resizes_count_once_the_size_has_settled()
    {
        var terminal = new FakeTerminal { Size = new CellSize(80, 25) };
        var detector = new ResizeDetector(terminal, _time);
        Assert.False(detector.HasSettledOnNewSize());

        foreach (var columns in new[] { 90, 100, 110 })
        {
            terminal.Size = new CellSize(columns, 25);
            Assert.False(detector.HasSettledOnNewSize());
            Advance(0.1);
        }

        Assert.False(detector.HasSettledOnNewSize());
        Advance(0.1);
        Assert.True(detector.HasSettledOnNewSize());
        Assert.Equal(new CellSize(110, 25), detector.SettledSize);
        Assert.False(detector.HasSettledOnNewSize());
    }

    [Fact]
    public void Tolerance_rises_for_slow_terminals_and_recovers()
    {
        var tolerance = new AdaptiveTolerance(TimeSpan.FromMilliseconds(40));
        Assert.Equal(AdaptiveTolerance.Minimum, tolerance.Value);

        for (var frame = 0; frame < 50; frame++)
            tolerance.Record(TimeSpan.FromMilliseconds(80));
        Assert.Equal(AdaptiveTolerance.Maximum, tolerance.Value);

        for (var frame = 0; frame < 50; frame++)
            tolerance.Record(TimeSpan.FromMilliseconds(1));
        Assert.Equal(AdaptiveTolerance.Minimum, tolerance.Value);
    }

    [Fact]
    public void Frame_times_do_not_drift_over_long_videos()
    {
        var ntsc = new FrameRate(30000, 1001);

        Assert.Equal(TimeSpan.FromSeconds(3603.6), ntsc.TimeOf(108_000));
        Assert.Equal(new FrameRate(30, 1), FrameRate.Min(new FrameRate(30, 1), new FrameRate(60, 1)));
        Assert.Equal(23.976, FrameRate.FromFramesPerSecond(23.976).FramesPerSecond);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 100)]
    [InlineData(250, 200)]
    [InlineData(2300, 2300)]
    public void A_position_belongs_to_the_frame_that_started_last(int milliseconds, int expectedMilliseconds)
    {
        var start = new FrameRate(10, 1).StartOfFrameAt(TimeSpan.FromMilliseconds(milliseconds));

        Assert.Equal(expectedMilliseconds, start.TotalMilliseconds);
    }

    private void Advance(double seconds) => _time.Advance(TimeSpan.FromSeconds(seconds));
}
