using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using VideoToAscii.Models;

namespace VideoToAscii.Tests.Support;

internal sealed partial class VirtualScreen(CellSize size)
{
    private readonly Cell[,] _cells = new Cell[size.Rows, size.Columns];
    private int _row;
    private int _column;
    private Color _foreground;
    private Color _background;

    public int WrittenGlyphs { get; private set; }

    public Cell this[int column, int row] => _cells[row, column];

    public void Write(ReadOnlySpan<byte> utf8Text)
    {
        foreach (Match token in Tokens().Matches(Encoding.UTF8.GetString(utf8Text)))
        {
            if (token.Groups["glyph"] is { Success: true, Value: [var glyph] })
                Put(glyph);
            else if (!token.Groups["private"].Success)
                Execute(token.Groups["command"].Value[0], ParseNumbers(token.Groups["numbers"].Value));
        }
    }

    private void Put(char glyph)
    {
        _cells[_row, _column++] = new Cell(glyph, _foreground, _background);
        WrittenGlyphs++;
    }

    private void Execute(char command, int[] numbers)
    {
        switch (command, numbers)
        {
            case ('H', [var row, var column]):
                (_row, _column) = (row - 1, column - 1);
                break;
            case ('C', [var columns]):
                _column += columns;
                break;
            case ('J', [2]):
                Array.Clear(_cells);
                break;
            case ('m', [0]):
                (_foreground, _background) = (default, default);
                break;
            case ('m', [38, 2, var red, var green, var blue]):
                _foreground = new Color((byte)red, (byte)green, (byte)blue);
                break;
            case ('m', [48, 2, var red, var green, var blue]):
                _background = new Color((byte)red, (byte)green, (byte)blue);
                break;
            default:
                throw new InvalidOperationException($"Unexpected sequence: {command} [{string.Join(' ', numbers)}]");
        }
    }

    private static int[] ParseNumbers(string text) =>
        [.. text.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(number => int.Parse(number, CultureInfo.InvariantCulture))];

    [GeneratedRegex(@"\e\[(?<private>\?)?(?<numbers>[\d;]*)(?<command>[A-Za-z])|(?<glyph>[^\e])")]
    private static partial Regex Tokens();
}
