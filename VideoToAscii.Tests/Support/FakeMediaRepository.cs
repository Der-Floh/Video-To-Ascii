using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeMediaRepository(Func<VideoRequest, IMediaStream> openVideo) : IMediaRepository
{
    public static readonly MediaInfo Media =
        new("clip.mp4", TimeSpan.Zero, TimeSpan.FromSeconds(1), new VideoStreamInfo(0, TimeSpan.Zero, 2, new FrameRate(10, 1)), []);

    public List<VideoRequest> VideoRequests { get; } = [];

    public List<FakeMediaStream> AudioStreams { get; } = [];

    public Task<MediaInfo> GetInfoAsync(string filePath, CancellationToken cancellationToken) => Task.FromResult(Media);

    public IMediaStream OpenRgbFrames(MediaInfo media, VideoRequest request)
    {
        VideoRequests.Add(request);
        return openVideo(request);
    }

    public IMediaStream OpenPcmSamples(MediaInfo media, AudioStreamInfo stream, TimeSpan start)
    {
        var samples = new FakeMediaStream(byteCount: 100_000);
        AudioStreams.Add(samples);
        return samples;
    }
}
