namespace VideoToAscii.Repositories;

internal interface IMediaStream : IDisposable
{
    int Read(Span<byte> buffer);
}
