using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class ColorHistogram
{
    private readonly int[] _counts = new int[ColorGrid.Size];
    private readonly List<int> _usedIndexes = [];
    private ColorCount[] _colors = [];

    public Memory<ColorCount> CountColorsOf(AsciiFrame frame, CellColors usedColors)
    {
        foreach (var index in _usedIndexes)
            _counts[index] = 0;

        _usedIndexes.Clear();

        foreach (var cell in frame.Cells)
        {
            if (usedColors.HasFlag(CellColors.Foreground))
                Count(cell.Foreground);

            if (usedColors.HasFlag(CellColors.Background))
                Count(cell.Background);
        }

        return CollectColors();
    }

    private void Count(Color color)
    {
        var index = ColorGrid.IndexOf(color);
        if (_counts[index]++ == 0)
            _usedIndexes.Add(index);
    }

    private Memory<ColorCount> CollectColors()
    {
        if (_colors.Length < _usedIndexes.Count)
            _colors = new ColorCount[_usedIndexes.Capacity];

        for (var position = 0; position < _usedIndexes.Count; position++)
        {
            var index = _usedIndexes[position];
            _colors[position] = new ColorCount(index, ColorGrid.ColorAt(index), _counts[index]);
        }

        return _colors.AsMemory(0, _usedIndexes.Count);
    }
}
