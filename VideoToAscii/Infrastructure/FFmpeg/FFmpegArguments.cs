using System.Globalization;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.FFmpeg;

internal static class FFmpegArguments
{
    private static readonly string[] Common = ["-hide_banner", "-loglevel", "error", "-nostdin"];

    public static IReadOnlyList<string> ForProbe(string filePath) =>
        ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", ToInput(filePath)];

    public static IReadOnlyList<string> ForVideo(MediaInfo media, VideoRequest request)
    {
        string[] acceleration = request.UseHardwareDecoding ? ["-hwaccel", "auto"] : [];
        var origin = ToSeconds(media.StartTime + request.Start);
        var filters =
            $"fps={request.FrameRate}:start_time={origin}," +
            $"scale={request.Size.Width}:{request.Size.Height}:flags=area," +
            "setpts=PTS-STARTPTS";

        return
        [
            .. Common,
            .. acceleration,
            .. InputAt(media, request.Start),
            "-map", $"0:{media.Video.Index}",
            "-vf", filters,
            "-pix_fmt", "rgb24",
            "-f", "rawvideo", "pipe:1",
        ];
    }

    public static IReadOnlyList<string> ForAudio(MediaInfo media, AudioStreamInfo stream, TimeSpan start)
    {
        var originInSamples = Math.Round((media.StartTime + start).TotalSeconds * AudioFormat.SampleRate);

        return
        [
            .. Common,
            .. InputAt(media, start),
            "-map", $"0:{stream.Index}",
            "-af", $"aresample={AudioFormat.SampleRate}:async=1:first_pts={originInSamples}",
            "-ac", $"{AudioFormat.Channels}",
            "-f", "s16le", "pipe:1",
        ];
    }

    // Two ffmpeg processes only agree on time zero with -copyts plus an explicit origin in their filters.
    // Otherwise each one shifts its own stream to zero and a late audio track plays too early.
    private static string[] InputAt(MediaInfo media, TimeSpan start)
    {
        string[] seek = start > TimeSpan.Zero ? ["-ss", ToSeconds(start)] : [];
        return ["-copyts", .. seek, "-i", ToInput(media.FilePath)];
    }

    private static string ToInput(string filePath) => $"file:{filePath}";

    private static string ToSeconds(TimeSpan time) => time.TotalSeconds.ToString("0.######", CultureInfo.InvariantCulture);
}
