namespace VideoToAscii.Models;

internal sealed record PlaybackOptions
{
    public required string FilePath { get; init; }
    public required string Strategy { get; init; }
    public bool WithAudio { get; init; }
}
