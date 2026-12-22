using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal sealed class PlayerControls(IPlayerInput input, Playhead playhead, VolumeControl volume, TimeSpan? duration)
{
    private TimeSpan? _seekTarget;

    public bool HasQuit { get; private set; }

    public void HandleInput()
    {
        while (input.TryRead(out var command))
        {
            Action handle = command switch
            {
                TogglePause => playhead.TogglePause,
                SeekBy seek => () => RequestSeek(seek.Offset),
                ChangeVolumeBy change => () => volume.ChangeBy(change.Difference),
                ToggleMute => volume.ToggleMute,
                Quit => () => HasQuit = true,
            };
            handle();
        }
    }

    public TimeSpan? TakeSeekTarget()
    {
        var target = _seekTarget;
        _seekTarget = null;
        return target;
    }

    private void RequestSeek(TimeSpan offset)
    {
        var target = (_seekTarget ?? playhead.Position) + offset;
        var end = duration ?? TimeSpan.MaxValue;

        _seekTarget = target < TimeSpan.Zero ? TimeSpan.Zero : target < end ? target : end;
    }
}
