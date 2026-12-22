namespace VideoToAscii.Models;

internal sealed class AsciiFrame(CellSize size)
{
    public CellSize Size => size;

    public Cell[] Cells { get; } = new Cell[size.CellCount];

    public TimeSpan Timestamp { get; set; }

    public Color[]? Palette { get; set; }

    public ReadOnlySpan<Cell> Row(int row) => Cells.AsSpan(row * size.Columns, size.Columns);
}
