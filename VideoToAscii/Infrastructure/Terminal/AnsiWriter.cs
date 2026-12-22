using System.Text;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Terminal;

internal sealed class AnsiWriter
{
    private const int MaxNumberLength = 11;
    private const int MaxGlyphLength = 3;

    private byte[] _buffer = new byte[64 * 1024];
    private int _length;
    private Color? _foreground;
    private Color? _background;

    public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, _length);

    public void Clear()
    {
        _length = 0;
        _foreground = null;
        _background = null;
    }

    public void MoveTo(int column, int row)
    {
        Append("\e["u8);
        Append(row + 1);
        Append(";"u8);
        Append(column + 1);
        Append("H"u8);
    }

    public void MoveRight(int columns)
    {
        Append("\e["u8);
        Append(columns);
        Append("C"u8);
    }

    public void ResetColors()
    {
        Append("\e[0m"u8);
        _foreground = null;
        _background = null;
    }

    public Cell AppendCell(Cell cell, CellColors colors, int tolerance)
    {
        if (colors.HasFlag(CellColors.Foreground))
            UseColor(ref _foreground, cell.Foreground, tolerance, "\e[38;2;"u8);

        if (colors.HasFlag(CellColors.Background))
            UseColor(ref _background, cell.Background, tolerance, "\e[48;2;"u8);

        Append(cell.Glyph);
        return new Cell(cell.Glyph, _foreground ?? default, _background ?? default);
    }

    public void Append(ReadOnlySpan<byte> utf8Text)
    {
        utf8Text.CopyTo(Reserve(utf8Text.Length));
        _length += utf8Text.Length;
    }

    private void Append(char glyph) => _length += new Rune(glyph).EncodeToUtf8(Reserve(MaxGlyphLength));

    private void Append(int number)
    {
        number.TryFormat(Reserve(MaxNumberLength), out var written);
        _length += written;
    }

    private void UseColor(ref Color? active, Color wanted, int tolerance, ReadOnlySpan<byte> sequence)
    {
        if (active is { } color && color.LooksLike(wanted, tolerance))
            return;

        Append(sequence);
        Append(wanted.Red);
        Append(";"u8);
        Append(wanted.Green);
        Append(";"u8);
        Append(wanted.Blue);
        Append("m"u8);
        active = wanted;
    }

    private Span<byte> Reserve(int count)
    {
        if (_length + count > _buffer.Length)
            Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _length + count));

        return _buffer.AsSpan(_length);
    }
}
