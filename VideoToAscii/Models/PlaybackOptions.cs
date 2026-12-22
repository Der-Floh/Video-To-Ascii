namespace VideoToAscii.Models;

internal sealed record PlaybackOptions : MediaOptions
{
    public bool WithAudio { get; init; }
    public int Volume { get; init; } = 100;
    public bool Loop { get; init; }
    public TimeSpan Buffer { get; init; } = TimeSpan.FromSeconds(1);
    public bool ShowStatistics { get; init; }
}
