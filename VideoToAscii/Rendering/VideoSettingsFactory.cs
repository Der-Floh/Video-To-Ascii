using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class VideoSettingsFactory(FrameRendererCatalog renderers)
{
    private static readonly FrameRate HighestDefaultFrameRate = new(60, 1);

    public VideoSettings Create(MediaInfo media, MediaOptions options)
    {
        if (options.Start >= media.Duration)
            throw new VideoToAsciiException($"The start position is after the end of the video ({media.Duration:hh\\:mm\\:ss}).");

        return new VideoSettings(
            media,
            renderers.Get(options.Strategy),
            options.FrameRate ?? FrameRate.Min(media.Video.FrameRate, HighestDefaultFrameRate),
            options.UseHardwareDecoding)
        {
            MaximumColors = options.MaximumColors,
        };
    }
}
