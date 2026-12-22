using System.Globalization;

namespace VideoToAscii.Models;

internal sealed record PlaybackReport(
    int ShownFrames, int DroppedFrames, TimeSpan AverageDelay, TimeSpan LongestDelay, double KibibytesPerFrame, string? Warning)
{
    public override string ToString() => string.Create(
        CultureInfo.InvariantCulture,
        $"{ShownFrames} frames shown, {DroppedFrames} dropped. " +
        $"A/V offset: {AverageDelay.TotalMilliseconds:0.0} ms on average, {LongestDelay.TotalMilliseconds:0.0} ms at most. " +
        $"{KibibytesPerFrame:0} KiB per frame.");
}
