using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal static class ColorGrid
{
    public const int Size = 1 << (3 * BitsPerChannel);

    private const int BitsPerChannel = 6;
    private const int DroppedBits = 8 - BitsPerChannel;
    private const int ChannelMask = (1 << BitsPerChannel) - 1;

    public static int IndexOf(Color color) =>
        (color.Red >> DroppedBits << (2 * BitsPerChannel))
        | (color.Green >> DroppedBits << BitsPerChannel)
        | (color.Blue >> DroppedBits);

    public static Color ColorAt(int index) => new(
        ToByte(index >> (2 * BitsPerChannel)),
        ToByte((index >> BitsPerChannel) & ChannelMask),
        ToByte(index & ChannelMask));

    private static byte ToByte(int channel) => (byte)((channel << DroppedBits) | (channel >> (BitsPerChannel - DroppedBits)));
}
