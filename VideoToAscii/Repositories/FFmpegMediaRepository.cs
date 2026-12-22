using System.Diagnostics;
using System.Text;

using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Models;

namespace VideoToAscii.Repositories;

internal sealed class FFmpegMediaRepository(FFmpegLocator locator) : IMediaRepository
{
    private volatile bool _hasHardwareDecodingFailed;

    public async Task<MediaInfo> GetInfoAsync(string filePath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(locator.Find("ffprobe"), FFmpegArguments.ForProbe(filePath))
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        var result = await Process.RunAndCaptureTextAsync(startInfo, cancellationToken);

        if (result.ExitStatus.ExitCode != 0)
            throw new VideoToAsciiException($"Could not read \"{Path.GetFileName(filePath)}\": {ReasonFrom(result.StandardError)}");

        return ProbeParser.Parse(filePath, result.StandardOutput);
    }

    public IMediaStream OpenRgbFrames(MediaInfo media, VideoRequest request)
    {
        if (!request.UseHardwareDecoding || _hasHardwareDecodingFailed)
            return OpenSoftwareStreamAtFrame(0);

        return new SoftwareFallbackStream(StartFFmpeg(FFmpegArguments.ForVideo(media, request)), request.Size.ByteCount, frame =>
        {
            _hasHardwareDecodingFailed = true;
            return OpenSoftwareStreamAtFrame(frame);
        });

        IMediaStream OpenSoftwareStreamAtFrame(long frame) => StartFFmpeg(FFmpegArguments.ForVideo(media, request with
        {
            Start = request.Start + request.FrameRate.TimeOf(frame),
            UseHardwareDecoding = false,
        }));
    }

    public IMediaStream OpenPcmSamples(MediaInfo media, AudioStreamInfo stream, TimeSpan start) =>
        StartFFmpeg(FFmpegArguments.ForAudio(media, stream, start));

    private FFmpegStream StartFFmpeg(IReadOnlyList<string> arguments) => FFmpegStream.Start(locator.Find("ffmpeg"), arguments);

    private static string ReasonFrom(string errorLog) => errorLog.Trim().Split('\n')[^1].Split(": ")[^1];
}
