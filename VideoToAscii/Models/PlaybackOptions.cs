namespace VideoToAscii.Models;

internal sealed record PlaybackOptions
{
    public required string FilePath { get; init; }
    public required string Strategy { get; init; }
    public bool WithAudio { get; init; }
    public FrameRate? FrameRate { get; init; }
    public CellSize? Size { get; init; }
    public TimeSpan Buffer { get; init; } = TimeSpan.FromSeconds(1);
    public bool UseHardwareDecoding { get; init; } = true;
    public int Volume { get; init; } = 100;
    public TimeSpan Start { get; init; }
    public bool Loop { get; init; }
    public bool ShowStatistics { get; init; }
}
