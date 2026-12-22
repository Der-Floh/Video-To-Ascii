using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal sealed class ResizeDetector(ITerminal terminal, TimeProvider time)
{
    public static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(150);

    private CellSize _latestSize = terminal.Size;
    private long _latestSizeSince;

    public CellSize SettledSize { get; private set; } = terminal.Size;

    public bool HasSettledOnNewSize()
    {
        var currentSize = terminal.Size;
        if (currentSize != _latestSize)
        {
            _latestSize = currentSize;
            _latestSizeSince = time.GetTimestamp();
        }

        if (_latestSize == SettledSize || time.GetElapsedTime(_latestSizeSince) < SettleTime)
            return false;

        SettledSize = _latestSize;
        return true;
    }
}
