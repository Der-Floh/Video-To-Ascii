using VideoToAscii.Playback;

namespace VideoToAscii.Infrastructure.Timing;

internal sealed class SleepingFrameTimer : IFrameTimer
{
    public void Wait(TimeSpan duration) => Thread.Sleep(duration);
}
