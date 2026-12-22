namespace VideoToAscii.Models;

internal static class AudioFormat
{
    public const int SampleRate = 48_000;
    public const int Channels = 2;
    public const int BytesPerFrame = Channels * sizeof(short);
    public const int BytesPerSecond = SampleRate * BytesPerFrame;

    public static TimeSpan DurationOf(long byteCount) =>
        TimeSpan.FromTicks((long)((Int128)byteCount * TimeSpan.TicksPerSecond / BytesPerSecond));
}
