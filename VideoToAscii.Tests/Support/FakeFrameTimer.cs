using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Playback;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeFrameTimer(FakeTimeProvider time) : IFrameTimer
{
    public Action<TimeSpan>? Waiting { get; set; }

    public void Wait(TimeSpan duration)
    {
        time.Advance(duration);
        Waiting?.Invoke(duration);
    }
}
