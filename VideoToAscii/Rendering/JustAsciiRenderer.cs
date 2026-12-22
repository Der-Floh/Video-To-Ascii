using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal sealed class JustAsciiRenderer() : GlyphRenderer("just-ascii", "  .:!+*e$@8", CellColors.None)
{
    protected override int BrightnessOf(Color pixel) =>
        (int)((0.2126f * pixel.Red) + (0.7152f * pixel.Green) + (0.0722f * pixel.Blue));

    protected override Color ColorOf(Color pixel) => default;
}
