namespace VideoToAscii.Models;

internal readonly record struct Cell(char Glyph, Color Foreground = default, Color Background = default)
{
    public bool LooksLike(Cell other, int tolerance) =>
        Glyph == other.Glyph
        && Foreground.LooksLike(other.Foreground, tolerance)
        && Background.LooksLike(other.Background, tolerance);
}
