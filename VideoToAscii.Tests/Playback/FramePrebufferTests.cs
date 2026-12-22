using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Playback;

public sealed class FramePrebufferTests
{
    private static readonly FilledAsciiRenderer Renderer = new();
    private static readonly FrameLayout Layout = FrameLayout.Fit(2, new CellSize(8, 2), Renderer);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void Prepares_frames_ahead_in_order_and_with_timestamps()
    {
        using var prebuffer = Create(new FakeMediaStream(Layout.Pixels.ByteCount * 8), capacity: 5);

        Assert.True(SpinWait.SpinUntil(() => prebuffer.Count == 5, Timeout));
        Assert.False(prebuffer.HasEnded);

        var timestamps = new List<double>();
        while (SpinWait.SpinUntil(() => prebuffer.Count > 0 || prebuffer.HasEnded, Timeout) && prebuffer.TryTake(out var frame))
        {
            timestamps.Add(frame.Timestamp.TotalSeconds);
            prebuffer.Recycle(frame);
        }

        Assert.Equal([3, 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7], timestamps);
        Assert.True(prebuffer.HasEnded);
    }

    [Fact]
    public void Ignores_an_incomplete_last_frame()
    {
        using var prebuffer = Create(new FakeMediaStream((Layout.Pixels.ByteCount * 2) + 1), capacity: 5);

        Assert.True(SpinWait.SpinUntil(() => prebuffer.HasEnded, Timeout));
        Assert.Equal(2, prebuffer.Count);
    }

    [Fact]
    public void Passes_decoding_errors_on_after_the_last_good_frame()
    {
        var failure = new VideoToAsciiException("broken stream");
        using var prebuffer = Create(new FakeMediaStream(Layout.Pixels.ByteCount, failure: failure), capacity: 5);

        Assert.True(SpinWait.SpinUntil(() => prebuffer.HasEnded, Timeout));
        Assert.True(prebuffer.TryTake(out _));
        Assert.Same(failure, Assert.Throws<VideoToAsciiException>(() => prebuffer.TryTake(out _)));
    }

    [Fact]
    public void Disposing_stops_decoding()
    {
        var video = new FakeMediaStream(int.MaxValue);
        var prebuffer = Create(video, capacity: 2);

        prebuffer.Dispose();

        Assert.True(video.IsDisposed);
    }

    private static FramePrebuffer Create(FakeMediaStream video, int capacity) =>
        new(new FrameDecoder(video, Renderer, Layout, new FrameRate(10, 1), start: TimeSpan.FromSeconds(3)), capacity);
}
