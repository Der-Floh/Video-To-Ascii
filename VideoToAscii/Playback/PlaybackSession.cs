namespace VideoToAscii.Playback;

internal sealed class PlaybackSession(VideoTrack video, IPlaybackClock clock, IFrameTimer timer, StatisticsLine? statisticsLine = null)
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromMilliseconds(10);

    private bool _isBuffering = true;

    private bool HasFinished => video.HasFinishedAt(clock.Position) && !clock.HasSoundLeft;

    public void Run(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && !HasFinished)
        {
            video.FollowTerminalSize(clock.Position);
            UpdateBuffering();
            video.ShowDueFrame(clock);
            statisticsLine?.Update(video.BufferedFrames, video.BufferCapacity);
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
