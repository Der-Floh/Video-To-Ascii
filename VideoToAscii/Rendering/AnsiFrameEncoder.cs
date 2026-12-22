using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class AnsiFrameEncoder(FrameLayout layout, CellColors colors)
{
    private readonly Cell?[] _shown = new Cell?[layout.Cells.CellCount];
    private readonly AnsiWriter _ansi = new();
    private Color[]? _palette;

    public ReadOnlySpan<byte> EncodeChanges(AsciiFrame frame, int tolerance)
    {
        if (frame.Palette != _palette)
        {
            _palette = frame.Palette;
            tolerance = ColorTolerance.None;
        }

        _ansi.Clear();
        _ansi.Append(AnsiSequences.BeginSynchronizedUpdate);

        for (var row = 0; row < frame.Size.Rows; row++)
        {
            var cells = frame.Row(row);
            var shownCells = _shown.AsSpan(row * frame.Size.Columns, frame.Size.Columns);
            int? cursorColumn = null;

            for (var column = 0; column < cells.Length; column++)
            {
                if (shownCells[column] is { } shown && cells[column].LooksLike(shown, tolerance))
                    continue;

                MoveCursor(cursorColumn, column, row);
                shownCells[column] = _ansi.AppendCell(cells[column], colors, tolerance);
                cursorColumn = column + 1;
            }
        }

        _ansi.Append(AnsiSequences.EndSynchronizedUpdate);
        return _ansi.Written;
    }

    private void MoveCursor(int? cursorColumn, int column, int row)
    {
        if (cursorColumn is null)
            _ansi.MoveTo(layout.Left + column, layout.Top + row);
        else if (cursorColumn != column)
            _ansi.MoveRight(column - cursorColumn.Value);
    }
}
