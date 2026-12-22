namespace VideoToAscii.Models;

internal sealed record MediaInfo(
    string FilePath,
    TimeSpan StartTime,
    TimeSpan? Duration,
    VideoStreamInfo Video,
    IReadOnlyList<AudioStreamInfo> AudioStreams);

internal sealed record VideoStreamInfo(int Index, double AspectRatio, FrameRate FrameRate);

internal sealed record AudioStreamInfo(int Index, string? Language, bool IsDefault);
