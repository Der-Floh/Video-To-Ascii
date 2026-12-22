using System.Numerics;

using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class ColorLimiter(int maximumColors, CellColors usedColors)
{
    private const double WorthwhileImprovement = 2;
    private const double UnnoticeableErrorPerColor = 25;
    private const int KeepFactor = 2;
    private const int KeepAllowance = 100;

    private readonly int _colorsPerCell = BitOperations.PopCount((uint)usedColors);
    private readonly ColorHistogram _histogram = new();
    private readonly ColorPalette _palette = new();
    private Cell[] _previousCells = [];

    public void Limit(AsciiFrame frame)
    {
        var hasNewPalette = AdaptPaletteTo(frame);
        var cells = frame.Cells;

        if (hasNewPalette || _previousCells.Length != cells.Length)
            _previousCells = [];

        for (var index = 0; index < cells.Length; index++)
            cells[index] = Limit(cells[index], _previousCells is [] ? null : _previousCells[index]);

        if (_previousCells is [])
            _previousCells = new Cell[cells.Length];

        cells.CopyTo(_previousCells, 0);
        frame.Palette = _palette.ColorsByGreen;
    }

    private bool AdaptPaletteTo(AsciiFrame frame)
    {
        var colors = _histogram.CountColorsOf(frame, usedColors);
        var boxes = ColorBox.Partition(colors, maximumColors);

        var achievableError = boxes.Sum(box => box.Error);
        var unnoticeableError = UnnoticeableErrorPerColor * frame.Cells.Length * _colorsPerCell;
        if (_palette.Represents(colors.Span, (WorthwhileImprovement * achievableError) + unnoticeableError))
            return false;

        _palette.Replace(boxes);
        return true;
    }

    private Cell Limit(Cell cell, Cell? previous) => new(
        cell.Glyph,
        usedColors.HasFlag(CellColors.Foreground) ? Limit(cell.Foreground, previous?.Foreground) : cell.Foreground,
        usedColors.HasFlag(CellColors.Background) ? Limit(cell.Background, previous?.Background) : cell.Background);

    private Color Limit(Color color, Color? previous)
    {
        var nearest = _palette.FindNearest(color);
        var keepDistance = (KeepFactor * color.DistanceTo(nearest)) + KeepAllowance;

        return previous is { } previousColor && color.DistanceTo(previousColor) <= keepDistance ? previousColor : nearest;
    }
}
