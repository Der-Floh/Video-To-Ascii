using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Rendering;

internal sealed class FrameDecoderFactory(IMediaRepository repository)
{
    public FrameDecoder OpenAt(TimeSpan start, FrameLayout layout, VideoSettings settings)
    {
        var firstFrame = settings.FrameRate.StartOfFrameAt(start);
        var request = new VideoRequest(layout.Pixels, settings.FrameRate, firstFrame, settings.UseHardwareDecoding);

        return new FrameDecoder(
            repository.OpenRgbFrames(settings.Media, request), settings.Renderer, layout, settings.FrameRate, firstFrame);
    }
}
