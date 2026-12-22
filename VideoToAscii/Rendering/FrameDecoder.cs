using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Rendering;

internal sealed class FrameDecoder(
    IMediaStream video, IFrameRenderer renderer, FrameLayout layout, FrameRate frameRate, TimeSpan start, ColorLimiter? colorLimiter = null) : IDisposable
{
    private readonly byte[] _pixels = new byte[layout.Pixels.ByteCount];
    private long _nextIndex;

    public AsciiFrame CreateFrame() => new(layout.Cells);

    public bool TryDecodeInto(AsciiFrame frame)
    {
        if (video.ReadUntilFull(_pixels) < _pixels.Length)
            return false;

        renderer.Render(_pixels, frame);
        colorLimiter?.Limit(frame);
        frame.Timestamp = start + frameRate.TimeOf(_nextIndex);
        _nextIndex++;
        return true;
    }

    public void Dispose() => video.Dispose();
}
