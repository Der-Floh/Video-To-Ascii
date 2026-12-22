using VideoToAscii.Models;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class FramePrebufferFactory(IMediaRepository repository) : IFrameSourceFactory
{
    public IFrameSource OpenAt(TimeSpan start, FrameLayout layout, VideoSettings settings)
    {
        var firstFrame = settings.FrameRate.NearestFrameTime(start);
        var request = new VideoRequest(layout.Pixels, settings.FrameRate, firstFrame, settings.UseHardwareDecoding);

        return new FramePrebuffer(
            repository.OpenRgbFrames(settings.Media, request),
            settings.Renderer,
            layout,
            settings.FrameRate,
            firstFrame,
            settings.BufferedFrames);
    }
}
