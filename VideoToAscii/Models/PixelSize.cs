namespace VideoToAscii.Models;

internal readonly record struct PixelSize(int Width, int Height)
{
    public const int BytesPerPixel = 3;

    public int ByteCount => Width * Height * BytesPerPixel;
}
