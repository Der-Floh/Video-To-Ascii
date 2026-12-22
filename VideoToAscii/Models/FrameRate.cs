using System.Globalization;

namespace VideoToAscii.Models;

internal readonly record struct FrameRate(int Numerator, int Denominator)
{
    public static readonly FrameRate Default = new(30, 1);

    public double FramesPerSecond => (double)Numerator / Denominator;

    public TimeSpan FrameDuration => TimeOf(1);

    public TimeSpan TimeOf(long frameIndex) =>
        TimeSpan.FromTicks((long)((Int128)frameIndex * TimeSpan.TicksPerSecond * Denominator / Numerator));

    public TimeSpan NearestFrameTime(TimeSpan time) => TimeOf((long)Math.Round(time / FrameDuration));

    public static FrameRate FromFramesPerSecond(double framesPerSecond) =>
        new((int)Math.Round(framesPerSecond * 1000), 1000);

    public static FrameRate Min(FrameRate first, FrameRate second) =>
        first.FramesPerSecond <= second.FramesPerSecond ? first : second;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Numerator}/{Denominator}");
}
