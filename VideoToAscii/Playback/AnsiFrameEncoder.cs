using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class AnsiFrameEncoder(FrameLayout layout, CellColors colors)
{
    private readonly Cell?[] _shown = new Cell?[layout.Cells.CellCount];
    private readonly AnsiWriter _ansi = new();

    public ReadOnlySpan<byte> EncodeChanges(AsciiFrame frame, int tolerance)
    {
        _ansi.Clear();
        _ansi.Append(AnsiSequences.BeginSynchronizedUpdate);

        Color? foreground = null;
        Color? background = null;

        for (var row = 0; row < frame.Size.Rows; row++)
        {
            var cells = frame.Row(row);
            var shownCells = _shown.AsSpan(row * frame.Size.Columns, frame.Size.Columns);
            int? cursorColumn = null;

            for (var column = 0; column < cells.Length; column++)
            {
                var cell = cells[column];
                if (shownCells[column] is { } shown && LooksLike(cell, shown, tolerance))
                    continue;

                MoveCursor(cursorColumn, column, row);

                if (colors.HasFlag(CellColors.Foreground) && !IsActive(foreground, cell.Foreground, tolerance))
                {
                    _ansi.SetForeground(cell.Foreground);
                    foreground = cell.Foreground;
                }

                if (colors.HasFlag(CellColors.Background) && !IsActive(background, cell.Background, tolerance))
                {
                    _ansi.SetBackground(cell.Background);
                    background = cell.Background;
                }

                _ansi.Append(cell.Glyph);
                shownCells[column] = new Cell(cell.Glyph, foreground ?? default, background ?? default);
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

    private static bool IsActive(Color? active, Color wanted, int tolerance) =>
        active is { } color && LooksLike(color, wanted, tolerance);

    private static bool LooksLike(Cell first, Cell second, int tolerance) =>
        first.Glyph == second.Glyph
        && LooksLike(first.Foreground, second.Foreground, tolerance)
        && LooksLike(first.Background, second.Background, tolerance);

    private static bool LooksLike(Color first, Color second, int tolerance) =>
        Math.Abs(first.Red - second.Red) <= tolerance
        && Math.Abs(first.Green - second.Green) <= tolerance
        && Math.Abs(first.Blue - second.Blue) <= tolerance;
}
