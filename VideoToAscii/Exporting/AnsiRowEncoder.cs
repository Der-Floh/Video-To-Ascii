using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Exporting;

internal sealed class AnsiRowEncoder(CellColors colors)
{
    private readonly AnsiWriter _ansi = new();

    public ReadOnlySpan<byte> Encode(ReadOnlySpan<Cell> row)
    {
        _ansi.Clear();

        foreach (var cell in row)
            _ansi.AppendCell(cell, colors, ColorTolerance.Unnoticeable);

        if (colors != CellColors.None)
            _ansi.ResetColors();

        return _ansi.Written;
    }
}
