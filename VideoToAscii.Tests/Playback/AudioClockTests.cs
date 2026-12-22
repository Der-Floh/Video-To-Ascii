using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Playback;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class AudioClockTests
{
    private static readonly TimeSpan Start = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(5);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeAudioOutput _output = new();
    private readonly FakeMediaStream _samples = new(byteCount: 0);
    private readonly AudioClock _clock;

    private int _reportedProblems;

    public AudioClockTests() => _clock = new AudioClock(_samples, _output, _time, Start, () => _reportedProblems++);

    [Fact]
    public void Waits_until_the_device_really_plays()
    {
        _clock.Resume();
        Advance(TimeSpan.FromMilliseconds(200), isAudible: false);

        Assert.True(_output.IsPlaying);
        Assert.Equal(Start, _clock.Position);
    }

    [Fact]
    public void Follows_a_device_that_reports_its_position_in_coarse_steps()
    {
        _clock.Resume();
        var truth = TimeSpan.Zero;

        for (var elapsed = TimeSpan.Zero; elapsed < TimeSpan.FromSeconds(5); elapsed += Step)
        {
            _time.Advance(Step);
            truth += Step;
            _output.Played = TimeSpan.FromMilliseconds(Math.Floor(truth.TotalMilliseconds / 10) * 10);

            if (truth > TimeSpan.FromSeconds(1))
                Assert.InRange((_clock.Position - Start - truth).TotalMilliseconds, -10, 1);
        }
    }

    [Fact]
    public void Corrects_a_device_that_runs_at_a_slightly_different_speed()
    {
        _clock.Resume();
        var played = TimeSpan.Zero;

        for (var elapsed = TimeSpan.Zero; elapsed < TimeSpan.FromMinutes(1); elapsed += Step)
        {
            _time.Advance(Step);
            played += Step * 1.002;
            _output.Played = played;
            _ = _clock.Position;
        }

        Assert.InRange((_clock.Position - Start - played).TotalMilliseconds, -2, 2);
    }

    [Fact]
    public void Holds_still_while_the_device_is_starved_and_never_runs_backwards()
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);
        var beforeStall = _clock.Position;

        Advance(TimeSpan.FromSeconds(3), isAudible: false);
        var duringStall = _clock.Position;
        Advance(TimeSpan.FromSeconds(1), isAudible: true);

        Assert.InRange((duringStall - beforeStall).TotalMilliseconds, 0, 51);
        Assert.InRange((_clock.Position - Start - _output.Played).TotalMilliseconds, -1, 1);
    }

    [Fact]
    public void Is_exact_again_right_after_a_stall()
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);
        Advance(TimeSpan.FromSeconds(1), isAudible: false);

        Advance(TimeSpan.FromMilliseconds(100), isAudible: true);

        Assert.InRange((_clock.Position - Start - _output.Played).TotalMilliseconds, -1, 1);
    }

    [Fact]
    public void Continues_without_sound_if_the_device_stops_responding()
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);
        var beforeFailure = _clock.Position;

        Advance(AudioClock.LongestStandstill + TimeSpan.FromSeconds(3), isAudible: false);

        Assert.InRange((_clock.Position - beforeFailure).TotalSeconds, 2.8, 3.1);
        Assert.False(_clock.HasSoundLeft);
        Assert.True(_samples.IsDisposed);
        Assert.Equal(1, _reportedProblems);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Only_reports_sound_that_ended_because_of_a_failure(bool hasFailed, int expectedProblems)
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);

        _output.HasFailed = hasFailed;
        _output.HasEnded = true;
        Advance(TimeSpan.FromSeconds(1), isAudible: false);

        Assert.Equal(expectedProblems, _reportedProblems);
    }

    [Fact]
    public void Does_not_mistake_a_long_pause_for_a_failed_device()
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);

        _clock.Pause();
        Advance(TimeSpan.FromMinutes(5), isAudible: false);
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(1), isAudible: true);

        Assert.True(_clock.HasSoundLeft);
        Assert.Equal(0, _reportedProblems);
        Assert.InRange((_clock.Position - Start - _output.Played).TotalMilliseconds, -1, 1);
    }

    [Fact]
    public void Pausing_and_resuming_controls_the_device()
    {
        _clock.Resume();
        _clock.Pause();
        Assert.False(_output.IsPlaying);

        _clock.Resume();
        Assert.True(_output.IsPlaying);
    }

    [Fact]
    public void Keeps_running_after_the_sound_has_ended()
    {
        _clock.Resume();
        Advance(TimeSpan.FromSeconds(2), isAudible: true);
        Assert.True(_clock.HasSoundLeft);

        _output.HasEnded = true;
        var whenSoundEnded = _clock.Position;
        Advance(TimeSpan.FromSeconds(3), isAudible: false);

        Assert.False(_clock.HasSoundLeft);
        Assert.Equal(TimeSpan.FromSeconds(3), _clock.Position - whenSoundEnded);

        _clock.Pause();
        var whenPaused = _clock.Position;
        Advance(TimeSpan.FromSeconds(1), isAudible: false);
        Assert.Equal(whenPaused, _clock.Position);
    }

    [Fact]
    public void Disposing_stops_decoding_and_the_device()
    {
        _clock.Dispose();

        Assert.True(_samples.IsDisposed);
        Assert.True(_output.IsDisposed);
    }

    private void Advance(TimeSpan duration, bool isAudible)
    {
        for (var elapsed = TimeSpan.Zero; elapsed < duration; elapsed += Step)
        {
            _time.Advance(Step);
            if (isAudible)
                _output.Played += Step;

            var previous = _clock.Position;
            Assert.True(_clock.Position >= previous);
        }
    }
}
