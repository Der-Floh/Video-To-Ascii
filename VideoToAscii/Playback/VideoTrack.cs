using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class VideoTrack : IDisposable
{
    private static readonly TimeSpan StallTolerance = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(1);

    private readonly IMediaRepository _repository;
    private readonly ITerminal _terminal;
    private readonly TimeProvider _time;
    private readonly VideoSettings _settings;
    private readonly PlaybackStatistics _statistics;
    private readonly ResizeDetector _resizeDetector;

    private FrameDisplay _display;
    private IFrameSource _frames;
    private FramePresenter _presenter;

    public VideoTrack(
        IMediaRepository repository, ITerminal terminal, TimeProvider time, VideoSettings settings, PlaybackStatistics statistics, TimeSpan start)
    {
        _repository = repository;
        _terminal = terminal;
        _time = time;
        _settings = settings;
        _statistics = statistics;
        _resizeDetector = new ResizeDetector(terminal, time);
        _display = CreateDisplay();
        _frames = OpenFrames(start);
        _presenter = new FramePresenter(_frames, _display, statistics, start);
    }

    public bool IsReady => _frames.HasEnded || _frames.Count == _frames.Capacity;

    public TimeSpan? NextFrameAt => _presenter.NextFrameAt;

    public bool HasStalledAt(TimeSpan position)
    {
        var tolerance = _presenter.HasShownFrame ? StallTolerance : StartTolerance;
        return !_frames.HasEnded && NextFrameAt is null && position - _presenter.ShownUntil > tolerance;
    }

    public bool HasFinishedAt(TimeSpan position) =>
        _frames.HasEnded && NextFrameAt is null && position >= _presenter.ShownUntil;

    public void ShowDueFrame(IPlaybackClock clock) => _presenter.ShowDueFrame(clock);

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

    private FramePrebuffer OpenFrames(TimeSpan start)
    {
        var request = new VideoRequest(_display.Layout.Pixels, _settings.FrameRate, start, _settings.UseHardwareDecoding);
        var video = _repository.OpenRgbFrames(_settings.Media, request);
        return new FramePrebuffer(video, _settings.Renderer, _display.Layout, _settings.FrameRate, start, _settings.BufferedFrames);
    }
}
