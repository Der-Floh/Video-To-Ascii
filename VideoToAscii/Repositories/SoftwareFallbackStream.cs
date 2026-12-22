namespace VideoToAscii.Repositories;

internal sealed class SoftwareFallbackStream(IMediaStream hardwareStream, int frameSize, Func<long, IMediaStream> openSoftwareStreamAtFrame) : IMediaStream
{
    private readonly Lock _gate = new();
    private IMediaStream _stream = hardwareStream;
    private long _deliveredBytes;
    private bool _usesSoftware;
    private bool _isDisposed;

    public int Read(Span<byte> buffer)
    {
        var count = ReadOrFallBack(buffer);
        _deliveredBytes += count;
        return count;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            _stream.Dispose();
        }
    }

    private int ReadOrFallBack(Span<byte> buffer)
    {
        try
        {
            return _stream.Read(buffer);
        }
        catch (VideoToAsciiException) when (!_usesSoftware)
        {
            ContinueInSoftware();
            return _stream.Read(buffer);
        }
    }

    private void ContinueInSoftware()
    {
        var (completeFrames, bytesOfNextFrame) = Math.DivRem(_deliveredBytes, frameSize);

        lock (_gate)
        {
            _stream.Dispose();
            _stream = openSoftwareStreamAtFrame(completeFrames);
            _usesSoftware = true;

            if (_isDisposed)
                _stream.Dispose();
        }

        _stream.ReadUntilFull(new byte[bytesOfNextFrame]);
    }
}
