using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class ColorPalette
{
    private const int SimilarDistance = 3 * 8 * 8;

    private static readonly Comparer<Color> ByGreen = Comparer<Color>.Create((first, second) => first.Green.CompareTo(second.Green));

    private readonly Color?[] _nearest = new Color?[ColorGrid.Size];
    private Color[] _colorsByGreen = [];

    public void Replace(IReadOnlyList<ColorBox> boxes)
    {
        var colors = new Color[boxes.Count];
        Array.Clear(_nearest);

        for (var position = 0; position < colors.Length; position++)
        {
            var average = boxes[position].Average;
            colors[position] = SearchNearest(average, SimilarDistance) ?? average;

            foreach (var color in boxes[position].Colors)
                _nearest[color.GridIndex] = colors[position];
        }

        Array.Sort(colors, ByGreen);
        _colorsByGreen = colors;
    }

    public bool Represents(ReadOnlySpan<ColorCount> colors, double maximumError)
    {
        if (_colorsByGreen is [])
            return false;

        foreach (var color in colors)
        {
            maximumError -= (double)color.Count * color.Color.DistanceTo(FindNearest(color.Color));
            if (maximumError < 0)
                return false;
        }

        return true;
    }

    public Color FindNearest(Color color) =>
        _nearest[ColorGrid.IndexOf(color)] ??= SearchNearest(color, maximumDistance: int.MaxValue).GetValueOrDefault();

    private Color? SearchNearest(Color wanted, int maximumDistance)
    {
        Color? nearest = null;
        var found = Array.BinarySearch(_colorsByGreen, wanted, ByGreen);
        var start = found < 0 ? ~found : found;

        for (var position = start; position < _colorsByGreen.Length && IsInReach(position); position++)
            Compare(position);

        for (var position = start - 1; position >= 0 && IsInReach(position); position--)
            Compare(position);

        return nearest;

        bool IsInReach(int position)
        {
            var greenDistance = _colorsByGreen[position].Green - wanted.Green;
            return greenDistance * greenDistance <= maximumDistance;
        }

        void Compare(int position)
        {
            var distance = _colorsByGreen[position].DistanceTo(wanted);
            if (distance <= maximumDistance)
                (nearest, maximumDistance) = (_colorsByGreen[position], distance - 1);
        }
    }
}
