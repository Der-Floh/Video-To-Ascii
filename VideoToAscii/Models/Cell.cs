namespace VideoToAscii.Models;

internal readonly record struct Cell(char Glyph, Color Foreground = default, Color Background = default);
