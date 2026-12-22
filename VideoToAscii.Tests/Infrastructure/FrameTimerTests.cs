using System.Diagnostics;

using Microsoft.Extensions.DependencyInjection;

using VideoToAscii.Playback;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Infrastructure;

[Collection<RunsAlone>]
public sealed class FrameTimerTests
{
    [Fact]
    public void Is_precise_enough_for_60_frames_per_second()
    {
        using var services = new ServiceCollection().AddVideoToAscii().BuildServiceProvider();
        var timer = services.GetRequiredService<IFrameTimer>();
        var requested = TimeSpan.FromMilliseconds(2);

        var waits = Enumerable.Range(0, 50).Select(_ =>
        {
            var startedAt = Stopwatch.GetTimestamp();
            timer.Wait(requested);
            return Stopwatch.GetElapsedTime(startedAt);
        }).Order().ToArray();

        Assert.InRange(waits[waits.Length / 2].TotalMilliseconds, 1.9, 8);
    }
}
