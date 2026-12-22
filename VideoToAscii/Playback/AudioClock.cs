using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class AudioClock(IMediaStream samples, IAudioOutput output, TimeProvider time, TimeSpan start) : IPlaybackClock
{
    private static readonly TimeSpan LargestDeviation = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan SmoothingTime = TimeSpan.FromMilliseconds(300);

    private readonly TimeSpan _start = start;
    private TimeSpan _position = start;
    private long? _updatedAt;
    private bool _isRunning;
    private SystemClock? _clockAfterSound;

    public TimeSpan Position
    {
        get
        {
            if (output.HasEnded)
                _clockAfterSound ??= CreateClockAfterSound();

            return _clockAfterSound?.Position ?? FollowSound();
        }
    }

    public bool HasSoundLeft => !output.HasEnded;

    public void Resume()
    {
        _isRunning = true;
        _clockAfterSound?.Resume();

        if (HasSoundLeft)
            output.Play();
    }

    public void Pause()
    {
        _isRunning = false;
        _clockAfterSound?.Pause();
        output.Pause();
    }

    public void Dispose()
    {
        samples.Dispose();
        output.Dispose();
    }

    private TimeSpan FollowSound()
    {
        var audible = _start + output.Played;
        var estimate = _updatedAt is { } updatedAt
            ? Estimate(audible, time.GetElapsedTime(updatedAt))
            : PickUpSound(audible);

        _updatedAt = estimate is null ? null : time.GetTimestamp();
        _position = estimate ?? _position;
        return _position;
    }

    private TimeSpan? PickUpSound(TimeSpan audible) => audible > _position ? audible : null;

    private TimeSpan? Estimate(TimeSpan audible, TimeSpan elapsed)
    {
        var predicted = _position + elapsed;
        var deviation = audible - predicted;

        var isStandingStill = deviation < -LargestDeviation;
        if (isStandingStill)
            return null;

        return deviation > LargestDeviation
            ? audible
            : predicted + (deviation * (elapsed / (elapsed + SmoothingTime)));
    }

    private SystemClock CreateClockAfterSound()
    {
        var clock = new SystemClock(time, _position);
        if (_isRunning)
            clock.Resume();

        return clock;
    }
}
