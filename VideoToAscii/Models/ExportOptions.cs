namespace VideoToAscii.Models;

internal sealed record ExportOptions
{
    public required string FilePath { get; init; }
    public required string OutputPath { get; init; }
    public required string Strategy { get; init; }
}
