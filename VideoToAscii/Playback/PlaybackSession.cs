namespace VideoToAscii.Playback;

internal sealed class PlaybackSession(
    VideoTrack video, Playhead playhead, PlayerControls controls, IFrameTimer timer, StatisticsLine? statisticsLine, TimeSpan? loopTo)
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromMilliseconds(10);

    private int? _shownFramesAtLastLoop;

    private bool HasFinished => video.HasFinishedAt(playhead.Position) && !playhead.HasSoundLeft;

    public void Run(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            controls.HandleInput();
            if (controls.HasQuit)
                return;

            if (video.HasShownPosition && controls.TakeSeekTarget() is { } seekTarget)
                MoveTo(seekTarget);
            else if (HasFinished && !TryLoop())
                return;

            video.FollowTerminalSize(playhead.Position);
            UpdateBuffering();
            video.ShowDueFrame(playhead.Position);
            statisticsLine?.Update(video.BufferedFrames, video.BufferCapacity);
            WaitForNextStep();
        }
    }

    private bool TryLoop()
    {
        var hasShownNothingSinceLastLoop = _shownFramesAtLastLoop == video.ShownFrames;
        if (loopTo is not { } loopStart || hasShownNothingSinceLastLoop)
            return false;

        _shownFramesAtLastLoop = video.ShownFrames;
        MoveTo(loopStart);
        return true;
    }

    private void MoveTo(TimeSpan position)
    {
        video.RestartAt(position);
        playhead.MoveTo(position);
    }

    private void UpdateBuffering()
    {
        if (playhead.IsBuffering && video.IsReady)
            playhead.ContinueAfterBuffering();
        else if (!playhead.IsBuffering && video.HasStalledAt(playhead.Position))
            playhead.WaitForBuffer();
    }

    private void WaitForNextStep()
    {
        var untilNextFrame = video.NextFrameAt - playhead.Position ?? LongestWait;
        if (untilNextFrame > TimeSpan.Zero)
            timer.Wait(untilNextFrame < LongestWait ? untilNextFrame : LongestWait);
    }
}
