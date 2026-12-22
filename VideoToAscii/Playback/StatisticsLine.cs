using System.Globalization;
using System.Text;

using VideoToAscii.Infrastructure.Terminal;

namespace VideoToAscii.Playback;

internal sealed class StatisticsLine(ITerminal terminal, TimeProvider time, PlaybackStatistics statistics)
{
    public const int Height = 1;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromMilliseconds(250);

    private readonly AnsiWriter _ansi = new();
    private long? _updatedAt;

    public void Update(int bufferedFrames, int bufferCapacity)
    {
        if (_updatedAt is { } updatedAt && time.GetElapsedTime(updatedAt) < UpdateInterval)
            return;

        _updatedAt = time.GetTimestamp();

        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"A/V {statistics.RecentDelay.TotalMilliseconds:+0;-0;0} ms | shown {statistics.ShownFrames} | dropped {statistics.DroppedFrames} | " +
            $"buffer {bufferedFrames}/{bufferCapacity} | {statistics.AverageKibibytesPerFrame:0} KiB/frame");
        var visibleText = text[..Math.Min(text.Length, terminal.Size.Columns)];

        _ansi.Clear();
        _ansi.ResetColors();
        _ansi.MoveTo(column: 0, row: terminal.Size.Rows - Height);
        _ansi.Append(Encoding.UTF8.GetBytes(visibleText));
        _ansi.Append(AnsiSequences.ClearRestOfLine);
        terminal.Write(_ansi.Written);
    }
}
