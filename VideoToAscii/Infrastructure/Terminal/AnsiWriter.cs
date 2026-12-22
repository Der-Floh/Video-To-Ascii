using System.Text;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Terminal;

internal sealed class AnsiWriter
{
    private const int MaxNumberLength = 11;
    private const int MaxGlyphLength = 3;

    private byte[] _buffer = new byte[64 * 1024];
    private int _length;

    public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, _length);

    public void Clear() => _length = 0;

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

    public void SetForeground(Color color) => SetColor("\e[38;2;"u8, color);

    public void SetBackground(Color color) => SetColor("\e[48;2;"u8, color);

    public void ResetColors() => Append("\e[0m"u8);

    public void Append(ReadOnlySpan<byte> utf8Text)
    {
        utf8Text.CopyTo(Reserve(utf8Text.Length));
        _length += utf8Text.Length;
    }

    public void Append(char glyph) => _length += new Rune(glyph).EncodeToUtf8(Reserve(MaxGlyphLength));

    private void Append(int number)
    {
        number.TryFormat(Reserve(MaxNumberLength), out var written);
        _length += written;
    }

    private void SetColor(ReadOnlySpan<byte> prefix, Color color)
    {
        Append(prefix);
        Append(color.Red);
        Append(";"u8);
        Append(color.Green);
        Append(";"u8);
        Append(color.Blue);
        Append("m"u8);
    }

    private Span<byte> Reserve(int count)
    {
        if (_length + count > _buffer.Length)
            Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _length + count));

        return _buffer.AsSpan(_length);
    }
}
