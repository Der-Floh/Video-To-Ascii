using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class PlaybackSessionTests
{
    private static readonly VideoSettings Settings = new(
        FakeMediaRepository.Media, new FilledAsciiRenderer(), new FrameRate(10, 1), TimeSpan.FromSeconds(1), MaximumSize: null, UseHardwareDecoding: false);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeFrameTimer _timer;
    private readonly FakeTerminal _terminal = new();
    private readonly PlaybackStatistics _statistics = new();

    public PlaybackSessionTests() => _timer = new FakeFrameTimer(_time);

    [Fact]
    public void Plays_every_frame_in_real_time()
    {
        var clock = Play(new FakeMediaRepository(request => new FakeVideoStream(request.Size.ByteCount * 8)));

        Assert.Equal(8, _statistics.ShownFrames);
        Assert.Equal(0, _statistics.DroppedFrames);
        Assert.InRange(clock.Position.TotalSeconds, 0.8, 0.82);
    }

    [Fact]
    public void Holds_the_clock_while_decoding_cannot_keep_up()
    {
        FakeVideoStream? video = null;
        var repository = new FakeMediaRepository(request =>
            video = new FakeVideoStream(request.Size.ByteCount * 14, stallAfterBytes: request.Size.ByteCount * 11));
        var stalledFor = TimeSpan.Zero;
        _timer.Waiting = duration =>
        {
            if (_statistics.ShownFrames < 11)
                return;

            stalledFor += duration;
            if (stalledFor > TimeSpan.FromSeconds(3))
                video!.Release();
        };

        var clock = Play(repository);

        Assert.Equal(14, _statistics.ShownFrames + _statistics.DroppedFrames);
        Assert.InRange(clock.Position.TotalSeconds, 1.4, 1.5);
    }

    [Fact]
    public void Restarts_the_picture_at_the_current_position_after_a_resize()
    {
        var repository = new FakeMediaRepository(request => new FakeVideoStream(request.Size.ByteCount * 8));
        _timer.Waiting = _ =>
        {
            if (_statistics.ShownFrames == 4)
                _terminal.Size = new CellSize(40, 20);
        };

        Play(repository);

        Assert.Equal(2, repository.VideoRequests.Count);
        Assert.Equal(new PixelSize(10, 5), repository.VideoRequests[0].Size);
        Assert.Equal(new PixelSize(20, 10), repository.VideoRequests[1].Size);
        Assert.InRange(repository.VideoRequests[1].Start.TotalSeconds, 0.3, 0.6);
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

        PlayUntil(cancellation.Token, new FakeMediaRepository(request => new FakeVideoStream(request.Size.ByteCount * 8)));

        Assert.Equal(3, _statistics.ShownFrames);
    }

    private SystemClock Play(FakeMediaRepository repository) => PlayUntil(TestContext.Current.CancellationToken, repository);

    private SystemClock PlayUntil(CancellationToken cancellationToken, FakeMediaRepository repository)
    {
        var clock = new SystemClock(_time, TimeSpan.Zero);
        using var video = new VideoTrack(repository, _terminal, _time, Settings, _statistics, TimeSpan.Zero);

        new PlaybackSession(video, clock, _timer).Run(cancellationToken);
        return clock;
    }
}
