using System.Diagnostics.CodeAnalysis;

using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class FramePresenterTests
{
    private static readonly CellSize Size = new(4, 2);
    private static readonly TimeSpan FrameDuration = TimeSpan.FromMilliseconds(100);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeTerminal _terminal;
    private readonly PlaybackStatistics _statistics = new();
    private readonly QueuedFrames _frames = new();
    private readonly SystemClock _clock;
    private readonly FramePresenter _presenter;

    public FramePresenterTests()
    {
        _terminal = new FakeTerminal(_time);
        _clock = new SystemClock(_time, TimeSpan.Zero);
        _clock.Resume();
        var layout = new FrameLayout(new PixelSize(4, 4), Size, Left: 0, Top: 0);
        var display = new FrameDisplay(_terminal, layout, CellColors.Foreground, FrameDuration, _time);
        _presenter = new FramePresenter(_frames, display, _statistics, start: TimeSpan.Zero);
    }

    [Fact]
    public void Waits_until_a_frame_is_due()
    {
        _frames.Add(TimeSpan.FromMilliseconds(100));

        _time.Advance(TimeSpan.FromMilliseconds(99));
        _presenter.ShowDueFrame(_clock.Position);
        Assert.Equal(0, _terminal.WriteCount);
        Assert.Equal(TimeSpan.FromMilliseconds(100), _presenter.NextFrameAt);

        _time.Advance(TimeSpan.FromMilliseconds(1));
        _presenter.ShowDueFrame(_clock.Position);
        Assert.Equal(1, _terminal.WriteCount);
        Assert.Equal(TimeSpan.FromMilliseconds(200), _presenter.ShownUntil);
    }

    [Fact]
    public void Shows_only_the_newest_due_frame_and_drops_the_rest()
    {
        foreach (var milliseconds in new[] { 0, 100, 200, 300 })
            _frames.Add(TimeSpan.FromMilliseconds(milliseconds));

        _time.Advance(TimeSpan.FromMilliseconds(250));
        _presenter.ShowDueFrame(_clock.Position);

        Assert.Equal(1, _terminal.WriteCount);
        Assert.Equal(2, _statistics.DroppedFrames);
        Assert.Equal(TimeSpan.FromMilliseconds(300), _presenter.NextFrameAt);
        Assert.Equal(3, _frames.RecycledCount);
    }

    [Fact]
    public void A_slow_terminal_loses_frames_but_never_falls_behind()
    {
        _terminal.WriteDuration = TimeSpan.FromMilliseconds(250);
        for (var index = 0; index < 50; index++)
            _frames.Add(index * FrameDuration);

        while (_presenter.NextFrameAt is { } next)
        {
            if (next > _clock.Position)
                _time.Advance(next - _clock.Position);

            _presenter.ShowDueFrame(_clock.Position);
        }

        Assert.Equal(50, _statistics.ShownFrames + _statistics.DroppedFrames);

        var lastFrameDue = 49 * FrameDuration;
        Assert.InRange(_clock.Position, lastFrameDue, lastFrameDue + (2 * _terminal.WriteDuration));
    }

    [Fact]
    public void Measures_how_late_frames_appear_except_for_the_first()
    {
        _terminal.WriteDuration = TimeSpan.FromMilliseconds(3);
        foreach (var milliseconds in new[] { 0, 100, 200 })
            _frames.Add(TimeSpan.FromMilliseconds(milliseconds));

        foreach (var milliseconds in new[] { 60, 45, 105 })
        {
            _time.Advance(TimeSpan.FromMilliseconds(milliseconds));
            _presenter.ShowDueFrame(_clock.Position);
        }

        Assert.Equal(3, _statistics.ShownFrames);
        Assert.InRange(_statistics.LongestDelay.TotalMilliseconds, 3, 20);
    }

    private sealed class QueuedFrames : IFrameSource
    {
        private readonly Queue<AsciiFrame> _frames = [];

        public int RecycledCount { get; private set; }

        public int Count => _frames.Count;

        public int Capacity => int.MaxValue;

        public bool HasEnded => true;

        public void Add(TimeSpan timestamp) => _frames.Enqueue(Frames.Filled(Size, new Cell('█'), timestamp));

        public bool TryTake([NotNullWhen(true)] out AsciiFrame? frame) => _frames.TryDequeue(out frame);

        public void Recycle(AsciiFrame frame) => RecycledCount++;

        public void Dispose()
        {
        }
    }
}
