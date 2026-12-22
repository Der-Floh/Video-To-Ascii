using VideoToAscii.Repositories;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeMediaStream(int byteCount, int? stallAfterBytes = null, Exception? failure = null) : IMediaStream
{
    private readonly ManualResetEventSlim _released = new(stallAfterBytes is null);
    private int _position;

    public bool IsDisposed { get; private set; }

    public void Release() => _released.Set();

    public int Read(Span<byte> buffer)
    {
        if (_position >= stallAfterBytes)
            _released.Wait();

        if (IsDisposed)
            return 0;

        if (failure is not null && _position >= byteCount)
            throw failure;

        var limit = _released.IsSet ? byteCount : stallAfterBytes!.Value;
        var count = Math.Min(buffer.Length, limit - _position);
        buffer[..count].Fill((byte)_position);
        _position += count;
        return count;
    }

    public void Dispose()
    {
        IsDisposed = true;
        _released.Set();
    }
}
