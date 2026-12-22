namespace VideoToAscii.Models;

internal readonly record struct CellSize(int Columns, int Rows)
{
    public int CellCount => Columns * Rows;
}
