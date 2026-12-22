namespace VideoToAscii.Models;

internal abstract record MediaOptions
{
    public required string FilePath { get; init; }
    public required string Strategy { get; init; }
    public TimeSpan Start { get; init; }
    public FrameRate? FrameRate { get; init; }
    public CellSize? Size { get; init; }
    public int MaximumColors { get; init; }
    public bool UseHardwareDecoding { get; init; } = true;
}
