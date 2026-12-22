namespace VideoToAscii.Playback;

internal sealed class Playhead(IPlaybackClockFactory clocks, TimeSpan start) : IDisposable
{
    private IPlaybackClock _clock = clocks.CreateAt(start);

    public TimeSpan Position => _clock.Position;

    public bool HasSoundLeft => _clock.HasSoundLeft;

    public bool IsPaused { get; private set; }

    public bool IsBuffering { get; private set; } = true;

    public void TogglePause()
    {
        IsPaused = !IsPaused;
        RunClockIfPossible();
    }

    public void WaitForBuffer()
    {
        IsBuffering = true;
        RunClockIfPossible();
    }

    public void ContinueAfterBuffering()
    {
        IsBuffering = false;
        RunClockIfPossible();
    }

    public void MoveTo(TimeSpan position)
    {
        _clock.Dispose();
        _clock = clocks.CreateAt(position);
        IsBuffering = true;
    }

    public void Dispose() => _clock.Dispose();

    private void RunClockIfPossible()
    {
        if (IsPaused || IsBuffering)
            _clock.Pause();
        else
            _clock.Resume();
    }
}
