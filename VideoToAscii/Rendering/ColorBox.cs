using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class ColorBox
{
    private readonly Memory<ColorCount> _colors;
    private readonly ChannelSpread _red;
    private readonly ChannelSpread _green;
    private readonly ChannelSpread _blue;

    private ColorBox(Memory<ColorCount> colors)
    {
        _colors = colors;
        _red = Measure(color => color.Red);
        _green = Measure(color => color.Green);
        _blue = Measure(color => color.Blue);
    }

    public double Error => _red.Error + _green.Error + _blue.Error;

    public ReadOnlySpan<ColorCount> Colors => _colors.Span;

    public Color Average => new(ToByte(_red), ToByte(_green), ToByte(_blue));

    public static IReadOnlyList<ColorBox> Partition(Memory<ColorCount> colors, int maximumBoxes)
    {
        var boxesByError = new PriorityQueue<ColorBox, double>(Comparer<double>.Create((first, second) => second.CompareTo(first)));
        Add(new ColorBox(colors));

        while (boxesByError.Count < maximumBoxes && boxesByError.Peek().Error > 0)
        {
            var (below, above) = boxesByError.Dequeue().SplitAtAverage();
            Add(below);
            Add(above);
        }

        return [.. boxesByError.UnorderedItems.Select(item => item.Element)];

        void Add(ColorBox box) => boxesByError.Enqueue(box, box.Error);
    }

    private (ColorBox Below, ColorBox Above) SplitAtAverage()
    {
        if (_red.Error >= _green.Error && _red.Error >= _blue.Error)
            return Split(color => color.Red <= _red.Average);

        return _green.Error >= _blue.Error
            ? Split(color => color.Green <= _green.Average)
            : Split(color => color.Blue <= _blue.Average);
    }

    private (ColorBox Below, ColorBox Above) Split(Predicate<Color> isBelow)
    {
        var colors = _colors.Span;
        var countBelow = 0;

        for (var position = 0; position < colors.Length; position++)
        {
            if (!isBelow(colors[position].Color))
                continue;

            (colors[countBelow], colors[position]) = (colors[position], colors[countBelow]);
            countBelow++;
        }

        return (new ColorBox(_colors[..countBelow]), new ColorBox(_colors[countBelow..]));
    }

    private ChannelSpread Measure(Func<Color, byte> channelOf)
    {
        long count = 0;
        long sum = 0;
        long sumOfSquares = 0;

        foreach (var color in _colors.Span)
        {
            long value = channelOf(color.Color);
            count += color.Count;
            sum += color.Count * value;
            sumOfSquares += color.Count * value * value;
        }

        var average = (double)sum / count;
        return new ChannelSpread(average, sumOfSquares - (average * sum));
    }

    private static byte ToByte(ChannelSpread channel) => (byte)Math.Round(channel.Average);

    private readonly record struct ChannelSpread(double Average, double Error);
}
