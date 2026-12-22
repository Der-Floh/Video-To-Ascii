using VideoToAscii.Models;

namespace VideoToAscii.Repositories;

internal interface IMediaRepository
{
    Task<MediaInfo> GetInfoAsync(string filePath, CancellationToken cancellationToken);

    IMediaStream OpenRgbFrames(MediaInfo media, VideoRequest request);

    IMediaStream OpenPcmSamples(MediaInfo media, AudioStreamInfo stream, TimeSpan start);
}
