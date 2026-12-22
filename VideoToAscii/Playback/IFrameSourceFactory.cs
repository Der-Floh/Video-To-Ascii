using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal interface IFrameSourceFactory
{
    IFrameSource OpenAt(TimeSpan start, FrameLayout layout, VideoSettings settings);
}
