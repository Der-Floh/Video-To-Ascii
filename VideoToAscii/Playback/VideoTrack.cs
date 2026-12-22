using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class VideoTrack : IDisposable
{
    private static readonly TimeSpan StallTolerance = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(1);

    private readonly IFrameSourceFactory _frameSources;
    private readonly ITerminal _terminal;
    private readonly TimeProvider _time;
    private readonly VideoSettings _settings;
    private readonly PlaybackStatistics _statistics;
    private readonly ResizeDetector _resizeDetector;

    private FrameDisplay _display;
    private IFrameSource _frames;
    private FramePresenter _presenter;

    public VideoTrack(
        IFrameSourceFactory frameSources, ITerminal terminal, TimeProvider time, VideoSettings settings, PlaybackStatistics statistics, TimeSpan start)
    {
        _frameSources = frameSources;
        _terminal = terminal;
        _time = time;
        _settings = settings;
        _statistics = statistics;
        _resizeDetector = new ResizeDetector(terminal, time);
        _display = CreateDisplay();
        _frames = OpenFrames(start);
        _presenter = new FramePresenter(_frames, _display, statistics, start);
    }

    public int ShownFrames => _statistics.ShownFrames;

    public int BufferedFrames => _frames.Count;

    public int BufferCapacity => _frames.Capacity;

    public bool IsReady => _frames.HasEnded || _frames.Count == _frames.Capacity;

    public bool HasShownPosition => _presenter.HasShownFrame || _frames.HasEnded;

    public TimeSpan? NextFrameAt => _presenter.NextFrameAt;

    public bool HasStalledAt(TimeSpan position)
    {
        var tolerance = _presenter.HasShownFrame ? StallTolerance : StartTolerance;
        return !_frames.HasEnded && NextFrameAt is null && position - _presenter.ShownUntil > tolerance;
    }

    public bool HasFinishedAt(TimeSpan position) =>
        _frames.HasEnded && NextFrameAt is null && position >= _presenter.ShownUntil;

    public void ShowDueFrame(TimeSpan position) => _presenter.ShowDueFrame(position);

    public void FollowTerminalSize(TimeSpan position)
    {
        if (!_resizeDetector.HasSettledOnNewSize())
            return;

        _terminal.Write(AnsiSequences.ClearScreen);
        _display = CreateDisplay();
        RestartAt(position);
    }

    public void RestartAt(TimeSpan position)
    {
        _frames.Dispose();
        _frames = OpenFrames(position);
        _presenter = new FramePresenter(_frames, _display, _statistics, position);
    }

    public void Dispose() => _frames.Dispose();

    private FrameDisplay CreateDisplay() => new(
        _terminal,
        _settings.LayoutFor(_resizeDetector.SettledSize),
        _settings.Renderer.Colors,
        _settings.FrameRate.FrameDuration,
        _time);

    private IFrameSource OpenFrames(TimeSpan start) => _frameSources.OpenAt(start, _display.Layout, _settings);
}
