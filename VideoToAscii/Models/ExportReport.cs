using System.Globalization;

namespace VideoToAscii.Models;

internal sealed record ExportReport(string OutputPath, long FrameCount, long ByteCount)
{
    private const double BytesPerMebibyte = 1024 * 1024;

    public override string ToString() => string.Create(
        CultureInfo.InvariantCulture,
        $"Exported {FrameCount} frames to {OutputPath} ({ByteCount / BytesPerMebibyte:0.0} MiB)");
}
