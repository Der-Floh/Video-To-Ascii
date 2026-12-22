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
        var firstFrame = media.TimeZero + request.Start;
        var halfFrame = request.FrameRate.FrameDuration / 2;
        var filters =
            $"fps={request.FrameRate}:start_time={ToSeconds(firstFrame)}," +
            $"scale={request.Size.Width}:{request.Size.Height}:flags=area," +
            "setpts=PTS-STARTPTS";

        return
        [
            .. Common,
            .. acceleration,
            .. InputFrom(media, firstFrame - halfFrame),
            "-map", $"0:{media.Video.Index}",
            "-vf", filters,
            "-r", $"{request.FrameRate}",
            "-pix_fmt", "rgb24",
            "-f", "rawvideo", "pipe:1",
        ];
    }

    public static IReadOnlyList<string> ForAudio(MediaInfo media, AudioStreamInfo stream, TimeSpan start)
    {
        var firstSample = media.TimeZero + start;
        var firstSampleIndex = Math.Round(firstSample.TotalSeconds * AudioFormat.SampleRate);

        return
        [
            .. Common,
            .. InputFrom(media, firstSample),
            "-map", $"0:{stream.Index}",
            "-af", $"aresample={AudioFormat.SampleRate}:async=1:first_pts={firstSampleIndex}",
            "-ac", $"{AudioFormat.Channels}",
            "-f", "s16le", "pipe:1",
        ];
    }

    // Two ffmpeg processes only agree on time zero with -copyts plus an explicit start in their filters.
    // Otherwise each one shifts its own stream to zero and a late audio track plays too early.
    private static string[] InputFrom(MediaInfo media, TimeSpan timestamp)
    {
        var seekPosition = timestamp - media.StartTime;
        string[] seek = seekPosition > TimeSpan.Zero ? ["-ss", ToSeconds(seekPosition)] : [];
        return ["-copyts", .. seek, "-i", ToInput(media.FilePath)];
    }

    private static string ToInput(string filePath) => $"file:{filePath}";

    private static string ToSeconds(TimeSpan time) => time.TotalSeconds.ToString("0.######", CultureInfo.InvariantCulture);
}
