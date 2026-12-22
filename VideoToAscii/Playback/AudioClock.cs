using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class AudioClock(IMediaStream samples, IAudioOutput output, TimeProvider time, TimeSpan start, Action soundStoppedResponding)
    : IPlaybackClock
{
    public static readonly TimeSpan LongestStandstill = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan LargestDeviation = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan SmoothingTime = TimeSpan.FromMilliseconds(300);

    private readonly TimeSpan _start = start;
    private TimeSpan _position = start;
    private long? _updatedAt;
    private long? _standingStillSince;
    private bool _isRunning;
    private SystemClock? _clockAfterSound;

    public TimeSpan Position
    {
        get
        {
            if (output.HasEnded)
                ContinueWithoutSound();

            return _clockAfterSound?.Position ?? FollowSound();
        }
    }

    public bool HasSoundLeft => _clockAfterSound is null && !output.HasEnded;

    public void Resume()
    {
        _isRunning = true;
        _standingStillSince = null;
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

        if (estimate is { } position)
        {
            _position = position;
            _updatedAt = time.GetTimestamp();
            _standingStillSince = null;
        }
        else
        {
            _updatedAt = null;
            GiveUpAfterLongStandstill();
        }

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

    private void GiveUpAfterLongStandstill()
    {
        if (!_isRunning)
            return;

        _standingStillSince ??= time.GetTimestamp();
        if (time.GetElapsedTime(_standingStillSince.Value) < LongestStandstill)
            return;

        ContinueWithoutSound();
        samples.Dispose();
        soundStoppedResponding();
    }

    private void ContinueWithoutSound()
    {
        if (_clockAfterSound is not null)
            return;

        if (output.HasFailed)
            soundStoppedResponding();

        _clockAfterSound = new SystemClock(time, _position);
        if (_isRunning)
            _clockAfterSound.Resume();
    }
}
