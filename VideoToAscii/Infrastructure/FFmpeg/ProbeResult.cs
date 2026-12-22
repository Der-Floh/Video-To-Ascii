using System.Text.Json.Serialization;

namespace VideoToAscii.Infrastructure.FFmpeg;

internal sealed record ProbeResult(ProbeFormat? Format, IReadOnlyList<ProbeStream>? Streams);

internal sealed record ProbeFormat(string? StartTime, string? Duration);

internal sealed record ProbeStream(
    int Index,
    string? CodecType,
    string? StartTime,
    int Width,
    int Height,
    string? SampleAspectRatio,
    string? AvgFrameRate,
    string? RFrameRate,
    ProbeDisposition? Disposition,
    ProbeTags? Tags,
    IReadOnlyList<ProbeSideData>? SideDataList);

internal sealed record ProbeDisposition(int Default, int AttachedPic);

internal sealed record ProbeTags(string? Language);

internal sealed record ProbeSideData(double Rotation);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(ProbeResult))]
internal sealed partial class ProbeJsonContext : JsonSerializerContext;
