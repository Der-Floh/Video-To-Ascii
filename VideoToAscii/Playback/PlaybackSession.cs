namespace VideoToAscii.Playback;

internal sealed class PlaybackSession(VideoTrack video, IPlaybackClock clock, IFrameTimer timer)
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromMilliseconds(10);

    private bool _isBuffering = true;

    public void Run(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && !video.HasFinishedAt(clock.Position))
        {
            video.FollowTerminalSize(clock.Position);
            UpdateBuffering();
            video.ShowDueFrame(clock);
            WaitForNextStep();
        }
    }

    private void UpdateBuffering()
    {
        if (_isBuffering && video.IsReady)
        {
            _isBuffering = false;
            clock.Resume();
        }
        else if (!_isBuffering && video.HasStalledAt(clock.Position))
        {
            _isBuffering = true;
            clock.Pause();
        }
    }

    private void WaitForNextStep()
    {
        var untilNextFrame = video.NextFrameAt - clock.Position ?? LongestWait;
        if (untilNextFrame > TimeSpan.Zero)
            timer.Wait(untilNextFrame < LongestWait ? untilNextFrame : LongestWait);
    }
}
