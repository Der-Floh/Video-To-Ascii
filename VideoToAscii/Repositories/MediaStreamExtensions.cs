namespace VideoToAscii.Repositories;

internal static class MediaStreamExtensions
{
    extension(IMediaStream stream)
    {
        public int ReadUntilFull(Span<byte> buffer)
        {
            var filled = 0;
            while (filled < buffer.Length)
            {
                var count = stream.Read(buffer[filled..]);
                if (count == 0)
                    break;

                filled += count;
            }

            return filled;
        }
    }
}
