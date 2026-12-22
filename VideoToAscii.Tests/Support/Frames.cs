using VideoToAscii.Models;

namespace VideoToAscii.Tests.Support;

internal static class Frames
{
    public static AsciiFrame Random(CellSize size, Random random)
    {
        var frame = new AsciiFrame(size);
        for (var index = 0; index < frame.Cells.Length; index++)
            frame.Cells[index] = new Cell("░▒▓█"[random.Next(4)], RandomColor(random), RandomColor(random));

        return frame;
    }

    public static AsciiFrame Filled(CellSize size, Cell cell, TimeSpan timestamp = default)
    {
        var frame = new AsciiFrame(size) { Timestamp = timestamp };
        frame.Cells.AsSpan().Fill(cell);
        return frame;
    }

    private static Color RandomColor(Random random) =>
        new((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
}
