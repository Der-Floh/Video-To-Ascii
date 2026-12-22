namespace VideoToAscii.Models;

internal sealed record MediaInfo(
    string FilePath,
    TimeSpan StartTime,
    TimeSpan? Duration,
    VideoStreamInfo Video,
    IReadOnlyList<AudioStreamInfo> AudioStreams)
{
    public TimeSpan TimeZero
    {
        get
        {
            var framesBeforePicture = Math.Ceiling((Video.StartTime - StartTime) / Video.FrameRate.FrameDuration);
            return Video.StartTime - Video.FrameRate.TimeOf((long)framesBeforePicture);
        }
    }
}

internal sealed record VideoStreamInfo(int Index, TimeSpan StartTime, double AspectRatio, FrameRate FrameRate);

internal sealed record AudioStreamInfo(int Index, string? Language, bool IsDefault);
