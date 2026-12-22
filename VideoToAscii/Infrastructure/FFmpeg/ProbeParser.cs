using System.Globalization;
using System.Text.Json;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.FFmpeg;

internal static class ProbeParser
{
    public static MediaInfo Parse(string filePath, string json)
    {
        var probe = Deserialize(filePath, json);
        var streams = probe?.Streams ?? [];
        var video = streams.FirstOrDefault(stream => stream is { CodecType: "video", Disposition: not { AttachedPic: 1 } })
            ?? throw new VideoToAsciiException($"\"{Path.GetFileName(filePath)}\" contains no video.");

        var startTime = ParseSeconds(probe?.Format?.StartTime) ?? TimeSpan.Zero;

        return new MediaInfo(
            filePath,
            startTime,
            ParseSeconds(probe?.Format?.Duration),
            new VideoStreamInfo(video.Index, ParseSeconds(video.StartTime) ?? startTime, AspectRatioOf(video), FrameRateOf(video)),
            [.. streams.Where(stream => stream.CodecType == "audio").Select(ToAudioStream)]);
    }

    private static ProbeResult? Deserialize(string filePath, string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, ProbeJsonContext.Default.ProbeResult);
        }
        catch (JsonException)
        {
            throw new VideoToAsciiException($"Could not understand what ffprobe reported about \"{Path.GetFileName(filePath)}\".");
        }
    }

    private static AudioStreamInfo ToAudioStream(ProbeStream stream) =>
        new(stream.Index, stream.Tags?.Language, stream.Disposition?.Default == 1);

    private static FrameRate FrameRateOf(ProbeStream video) =>
        ParseFrameRate(video.AvgFrameRate) ?? ParseFrameRate(video.RFrameRate) ?? FrameRate.Default;

    private static double AspectRatioOf(ProbeStream video)
    {
        var ratio = (double)video.Width / video.Height * SampleAspectRatioOf(video);
        return IsRotatedSideways(video) ? 1 / ratio : ratio;
    }

    private static double SampleAspectRatioOf(ProbeStream video) =>
        ParseRatio(video.SampleAspectRatio, ':') is var (width, height) ? (double)width / height : 1;

    private static bool IsRotatedSideways(ProbeStream video) =>
        video.SideDataList?.Any(data => Math.Abs(data.Rotation) % 180 is > 45 and < 135) ?? false;

    private static FrameRate? ParseFrameRate(string? text) =>
        ParseRatio(text, '/') is var (numerator, denominator) ? new FrameRate(numerator, denominator) : null;

    private static (int Numerator, int Denominator)? ParseRatio(string? text, char separator)
    {
        if (text?.Split(separator) is not [var left, var right])
            return null;

        return int.TryParse(left, CultureInfo.InvariantCulture, out var numerator)
            && int.TryParse(right, CultureInfo.InvariantCulture, out var denominator)
            && numerator > 0
            && denominator > 0
                ? (numerator, denominator)
                : null;
    }

    private static TimeSpan? ParseSeconds(string? text) =>
        double.TryParse(text, CultureInfo.InvariantCulture, out var seconds) ? TimeSpan.FromSeconds(seconds) : null;
}
