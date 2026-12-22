using VideoToAscii.Repositories;

namespace VideoToAscii.Tests.Repositories;

public sealed class SoftwareFallbackStreamTests
{
    private const int FrameSize = 10;

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(34)]
    [InlineData(50)]
    public void Continues_seamlessly_where_hardware_decoding_failed(int failsAfterBytes)
    {
        using var stream = Create(new NumberedBytes(end: 50, failsAt: failsAfterBytes), frame => new NumberedBytes(end: 50, start: (int)frame * FrameSize));

        var received = new byte[60];
        var count = stream.ReadUntilFull(received);

        Assert.Equal(50, count);
        Assert.Equal(Enumerable.Range(0, 50).Select(number => (byte)number), received[..count]);
    }

    [Fact]
    public void Reports_the_error_if_software_decoding_fails_too()
    {
        using var stream = Create(new NumberedBytes(end: 50, failsAt: 10), _ => new NumberedBytes(end: 50, start: 10, failsAt: 20));

        Assert.Throws<VideoToAsciiException>(() => stream.ReadUntilFull(new byte[50]));
    }

    [Fact]
    public void Disposes_both_streams()
    {
        var hardware = new NumberedBytes(end: 50, failsAt: 0);
        var software = new NumberedBytes(end: 50);
        var stream = Create(hardware, _ => software);
        stream.Read(new byte[5]);

        stream.Dispose();

        Assert.True(hardware.IsDisposed);
        Assert.True(software.IsDisposed);
    }

    private static SoftwareFallbackStream Create(NumberedBytes hardware, Func<long, IMediaStream> openSoftwareStreamAtFrame) =>
        new(hardware, FrameSize, openSoftwareStreamAtFrame);

    private sealed class NumberedBytes(int end, int start = 0, int? failsAt = null) : IMediaStream
    {
        private const int LargestChunk = 7;

        private int _position = start;

        public bool IsDisposed { get; private set; }

        public int Read(Span<byte> buffer)
        {
            if (_position == failsAt)
                throw new VideoToAsciiException("driver crashed");

            var count = Math.Min(Math.Min(buffer.Length, LargestChunk), (failsAt ?? end) - _position);
            for (var index = 0; index < count; index++)
                buffer[index] = (byte)_position++;

            return count;
        }

        public void Dispose() => IsDisposed = true;
    }
}
