namespace VideoToAscii.Models;

internal sealed record ExportOptions : MediaOptions
{
    public required string OutputPath { get; init; }
}
