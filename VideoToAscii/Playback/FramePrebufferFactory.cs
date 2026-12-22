using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class FramePrebufferFactory(FrameDecoderFactory decoders) : IFrameSourceFactory
{
    public IFrameSource OpenAt(TimeSpan start, FrameLayout layout, VideoSettings settings) =>
        new FramePrebuffer(decoders.OpenAt(start, layout, settings), settings.BufferedFrames);
}
