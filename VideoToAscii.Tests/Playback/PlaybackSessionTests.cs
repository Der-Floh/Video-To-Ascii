using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class PlaybackSessionTests
{
    private static readonly VideoSettings Settings =
        new(FakeMediaRepository.Media, new FilledAsciiRenderer(), new FrameRate(10, 1), UseHardwareDecoding: false);

    private static readonly TimeSpan FastDecoding = TimeSpan.FromMilliseconds(5);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeFrameTimer _timer;
    private readonly FakeTerminal _terminal = new();
    private readonly FakePlayerInput _input = new();
    private readonly VolumeControl _volume = new(50);
    private readonly PlaybackStatistics _statistics = new();
    private readonly Playhead _playhead;
    private readonly long _startedAt;

    public PlaybackSessionTests()
    {
        _timer = new FakeFrameTimer(_time);
        _playhead = new Playhead(new SystemClockFactory(_time), TimeSpan.Zero);
        _startedAt = _time.GetTimestamp();
    }

    private double ElapsedSeconds => _time.GetElapsedTime(_startedAt).TotalSeconds;

    [Fact]
    public void Plays_every_frame_in_real_time()
    {
        Play(Decode(frameCount: 50, _ => FastDecoding));

        Assert.Equal(50, _statistics.ShownFrames);
        Assert.Equal(0, _statistics.DroppedFrames);
        Assert.InRange(_playhead.Position.TotalSeconds, 5, 5.02);
    }

    [Fact]
    public void Pauses_the_clock_during_a_long_decoding_hiccup()
    {
        Play(Decode(frameCount: 40, index => index == 20 ? TimeSpan.FromSeconds(4) : FastDecoding));

        Assert.Equal(40, _statistics.ShownFrames + _statistics.DroppedFrames);
        Assert.InRange(_statistics.DroppedFrames, 0, 4);
        Assert.InRange(_playhead.Position.TotalSeconds, 4, 4.02);
        Assert.InRange(ElapsedSeconds, 6, 8);
    }

    [Fact]
    public void Shows_most_frames_even_if_decoding_is_slower_than_real_time()
    {
        Play(Decode(frameCount: 60, _ => TimeSpan.FromMilliseconds(200)));

        Assert.InRange(_statistics.ShownFrames, 40, 60);
        Assert.InRange(_playhead.Position.TotalSeconds, 6, 6.3);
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
        Assert.InRange(_playhead.Position.TotalSeconds, 5, 5.02);
        Assert.InRange(ElapsedSeconds, 5, 5.2);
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

    [Fact]
    public void Pausing_freezes_the_picture_until_continued()
    {
        var pausedFor = TimeSpan.Zero;
        OnceAfterFrames(10, () => _input.Press(new TogglePause()));
        _timer.Waiting += duration =>
        {
            if (_playhead.IsPaused && (pausedFor += duration) > TimeSpan.FromSeconds(3))
                _input.Press(new TogglePause());
        };

        Play(Decode(frameCount: 50, _ => FastDecoding));

        Assert.Equal(50, _statistics.ShownFrames);
        Assert.InRange(ElapsedSeconds, 8, 8.2);
    }

    [Fact]
    public void Seeking_continues_at_the_new_position()
    {
        var decoder = Decode(frameCount: 200, _ => FastDecoding);
        OnceAfterFrames(20, () => _input.Press(new SeekBy(TimeSpan.FromSeconds(5))));

        Play(decoder);

        Assert.InRange(decoder.Openings[1].Start.TotalSeconds, 6.9, 7.1);
        Assert.InRange(ElapsedSeconds, 15, 15.3);
        Assert.Equal(0, _statistics.DroppedFrames);
    }

    [Fact]
    public void Seeking_while_paused_shows_the_new_picture_and_stays_paused()
    {
        OnceAfterFrames(20, () => _input.Press(new TogglePause(), new SeekBy(TimeSpan.FromSeconds(3.14))));
        var positions = new HashSet<TimeSpan>();
        var framesWhilePaused = 0;
        _timer.Waiting += _ =>
        {
            if (!_playhead.IsPaused || _playhead.IsBuffering)
                return;

            positions.Add(_playhead.Position);
            framesWhilePaused = _statistics.ShownFrames;
            if (ElapsedSeconds > 10)
                _input.Press(new Quit());
        };

        Play(Decode(frameCount: 200, _ => FastDecoding));

        Assert.InRange(Assert.Single(positions).TotalSeconds, 5, 5.2);
        Assert.Equal(21, framesWhilePaused);
    }

    [Fact]
    public void Holding_the_seek_key_shows_a_picture_for_every_restart()
    {
        var timeToFirstFrame = TimeSpan.FromMilliseconds(120);
        var decoder = Decode(frameCount: 2000, index => index % 50 == 0 ? timeToFirstFrame : FastDecoding);
        var presses = 0;
        _timer.Waiting = _ =>
        {
            if (_statistics.ShownFrames >= 1 && presses < 60)
            {
                presses++;
                _input.Press(new SeekBy(TimeSpan.FromSeconds(1)));
            }
            else if (presses == 60 && _playhead.Position > TimeSpan.FromSeconds(61))
            {
                _input.Press(new Quit());
            }
        };

        Play(decoder);

        Assert.InRange(decoder.Openings.Count, 4, 15);
        Assert.True(_statistics.ShownFrames >= decoder.Openings.Count);
        Assert.InRange(decoder.Openings[^1].Start.TotalSeconds, 60, 60.5);
    }

    [Theory]
    [InlineData(-60, 0)]
    [InlineData(60, 10)]
    public void Seeking_stays_within_the_video(int offsetInSeconds, int expectedSeconds)
    {
        var decoder = Decode(frameCount: 100, _ => FastDecoding);
        OnceAfterFrames(20, () => _input.Press(new SeekBy(TimeSpan.FromSeconds(offsetInSeconds))));

        Play(decoder);

        Assert.Equal(expectedSeconds, decoder.Openings[1].Start.TotalSeconds);
    }

    [Fact]
    public void Looping_starts_over_at_the_given_position()
    {
        var decoder = Decode(frameCount: 30, _ => FastDecoding);
        OnceAfterFrames(70, () => _input.Press(new Quit()));

        Play(decoder, loopTo: TimeSpan.FromSeconds(1));

        Assert.Equal([0, 1, 1], decoder.Openings.Select(opening => opening.Start.TotalSeconds));
    }

    [Fact]
    public void Looping_ends_if_there_is_nothing_to_show()
    {
        var decoder = Decode(frameCount: 0, _ => FastDecoding);

        Play(decoder, loopTo: TimeSpan.Zero);

        Assert.InRange(decoder.Openings.Count, 1, 2);
    }

    [Fact]
    public void Volume_keys_reach_the_volume_control()
    {
        OnceAfterFrames(5, () => _input.Press(new ChangeVolumeBy(5), new ChangeVolumeBy(5), new ToggleMute()));

        Play(Decode(frameCount: 10, _ => FastDecoding));

        Assert.Equal(60, _volume.Level);
        Assert.True(_volume.IsMuted);
    }

    private void OnceAfterFrames(int frameCount, Action action)
    {
        var isDone = false;
        _timer.Waiting = _ =>
        {
            if (isDone || _statistics.ShownFrames < frameCount)
                return;

            isDone = true;
            action();
        };
    }

    private SimulatedDecoder Decode(int frameCount, Func<int, TimeSpan> decodingTimeOfFrame) => new(_time, frameCount, decodingTimeOfFrame);

    private void Play(SimulatedDecoder decoder, TimeSpan? loopTo = null) => PlayUntil(TestContext.Current.CancellationToken, decoder, loopTo);

    private void PlayUntil(CancellationToken cancellationToken, SimulatedDecoder decoder, TimeSpan? loopTo = null)
    {
        var duration = decoder.FrameCount * Settings.FrameRate.FrameDuration;
        var controls = new PlayerControls(_input, _playhead, _volume, duration);
        using var video = new VideoTrack(decoder, _terminal, _time, Settings, _statistics, TimeSpan.Zero);

        new PlaybackSession(video, _playhead, controls, _timer, statisticsLine: null, loopTo).Run(cancellationToken);
    }
}
