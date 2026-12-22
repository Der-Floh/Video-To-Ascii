using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class PlaybackSessionTests
{
    private static readonly VideoSettings Settings = new(
        FakeMediaRepository.Media, new FilledAsciiRenderer(), new FrameRate(10, 1), TimeSpan.FromSeconds(1), MaximumSize: null, ReservedRows: 0, UseHardwareDecoding: false);

    private static readonly TimeSpan FastDecoding = TimeSpan.FromMilliseconds(5);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeFrameTimer _timer;
    private readonly FakeTerminal _terminal = new();
    private readonly PlaybackStatistics _statistics = new();
    private readonly SystemClock _clock;
    private readonly long _startedAt;

    public PlaybackSessionTests()
    {
        _timer = new FakeFrameTimer(_time);
        _clock = new SystemClock(_time, TimeSpan.Zero);
        _startedAt = _time.GetTimestamp();
    }

    [Fact]
    public void Plays_every_frame_in_real_time()
    {
        Play(Decode(frameCount: 50, _ => FastDecoding));

        Assert.Equal(50, _statistics.ShownFrames);
        Assert.Equal(0, _statistics.DroppedFrames);
        Assert.InRange(_clock.Position.TotalSeconds, 5, 5.02);
    }

    [Fact]
    public void Pauses_the_clock_during_a_long_decoding_hiccup()
    {
        Play(Decode(frameCount: 40, index => index == 20 ? TimeSpan.FromSeconds(4) : FastDecoding));

        Assert.Equal(40, _statistics.ShownFrames + _statistics.DroppedFrames);
        Assert.InRange(_statistics.DroppedFrames, 0, 4);
        Assert.InRange(_clock.Position.TotalSeconds, 4, 4.02);
        Assert.InRange(_time.GetElapsedTime(_startedAt).TotalSeconds, 6, 8);
    }

    [Fact]
    public void Shows_most_frames_even_if_decoding_is_slower_than_real_time()
    {
        Play(Decode(frameCount: 60, _ => TimeSpan.FromMilliseconds(200)));

        Assert.InRange(_statistics.ShownFrames, 40, 60);
        Assert.InRange(_clock.Position.TotalSeconds, 6, 6.3);
    }

    [Fact]
    public void Restarts_only_the_picture_at_the_current_position_after_a_resize()
    {
        var decoder = Decode(frameCount: 50, _ => FastDecoding);
        _timer.Waiting = _ =>
        {
            if (_statistics.ShownFrames == 20)
                _terminal.Size = new CellSize(40, 20);
        };

        Play(decoder);

        Assert.Equal(2, decoder.Openings.Count);
        Assert.Equal(new PixelSize(10, 5), decoder.Openings[0].Layout.Pixels);
        Assert.Equal(new PixelSize(20, 10), decoder.Openings[1].Layout.Pixels);
        Assert.InRange(decoder.Openings[1].Start.TotalSeconds, 2, 2.2);
        Assert.InRange(_clock.Position.TotalSeconds, 5, 5.02);
        Assert.InRange(_time.GetElapsedTime(_startedAt).TotalSeconds, 5, 5.2);
    }

    [Fact]
    public void Stops_when_cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        _timer.Waiting = _ =>
        {
            if (_statistics.ShownFrames == 3)
                cancellation.Cancel();
        };

        PlayUntil(cancellation.Token, Decode(frameCount: 50, _ => FastDecoding));

        Assert.Equal(3, _statistics.ShownFrames);
    }

    private SimulatedDecoder Decode(int frameCount, Func<int, TimeSpan> decodingTimeOfFrame) => new(_time, frameCount, decodingTimeOfFrame);

    private void Play(SimulatedDecoder decoder) => PlayUntil(TestContext.Current.CancellationToken, decoder);

    private void PlayUntil(CancellationToken cancellationToken, SimulatedDecoder decoder)
    {
        using var video = new VideoTrack(decoder, _terminal, _time, Settings, _statistics, TimeSpan.Zero);
        new PlaybackSession(video, _clock, _timer).Run(cancellationToken);
    }
}
