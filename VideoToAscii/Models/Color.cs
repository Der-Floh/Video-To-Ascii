namespace VideoToAscii.Models;

internal readonly record struct Color(byte Red, byte Green, byte Blue)
{
    public bool LooksLike(Color other, int tolerance) =>
        Math.Abs(Red - other.Red) <= tolerance
        && Math.Abs(Green - other.Green) <= tolerance
        && Math.Abs(Blue - other.Blue) <= tolerance;
}
