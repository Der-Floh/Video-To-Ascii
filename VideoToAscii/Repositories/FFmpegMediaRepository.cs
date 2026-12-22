using System.Diagnostics;

using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Models;

namespace VideoToAscii.Repositories;

internal sealed class FFmpegMediaRepository(FFmpegLocator locator) : IMediaRepository
{
    public async Task<MediaInfo> GetInfoAsync(string filePath, CancellationToken cancellationToken)
    {
        var result = await Process.RunAndCaptureTextAsync(
            locator.Find("ffprobe"),
            FFmpegArguments.ForProbe(filePath),
            cancellationToken);

        if (result.ExitStatus.ExitCode != 0)
            throw new VideoToAsciiException($"Could not read \"{Path.GetFileName(filePath)}\": {ReasonFrom(result.StandardError)}");

        return ProbeParser.Parse(filePath, result.StandardOutput);
    }

    public IMediaStream OpenRgbFrames(MediaInfo media, VideoRequest request) =>
        FFmpegStream.Start(locator.Find("ffmpeg"), FFmpegArguments.ForVideo(media, request));

    public IMediaStream OpenPcmSamples(MediaInfo media, AudioStreamInfo stream, TimeSpan start) =>
        FFmpegStream.Start(locator.Find("ffmpeg"), FFmpegArguments.ForAudio(media, stream, start));

    private static string ReasonFrom(string errorLog) => errorLog.Trim().Split('\n')[^1].Split(": ")[^1];
}
