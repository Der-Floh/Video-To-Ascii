using VideoToAscii.Models;

namespace VideoToAscii.Rendering;

internal abstract class ColoredGlyphRenderer(string name, string glyphsFromDarkToBright)
    : GlyphRenderer(name, glyphsFromDarkToBright, CellColors.Foreground)
{
    private const float SaturationBoost = 0.3f;
    private const float FullBoostSaturation = 0.2f;

    protected override int BrightnessOf(Color pixel) =>
        (int)((0.267f * pixel.Red) + (0.642f * pixel.Green) + (0.091f * pixel.Blue));

    protected override Color ColorOf(Color pixel)
    {
        var strongest = Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue));
        var weakest = Math.Min(pixel.Red, Math.Min(pixel.Green, pixel.Blue));
        if (strongest == weakest)
            return pixel;

        var saturation = (float)(strongest - weakest) / strongest;
        var boost = SaturationBoost * Math.Min(saturation / FullBoostSaturation, 1);
        var factor = Math.Min(saturation + boost, 1) / saturation;

        return new Color(Intensify(pixel.Red), Intensify(pixel.Green), Intensify(pixel.Blue));

        byte Intensify(byte channel) => (byte)MathF.Round(strongest - ((strongest - channel) * factor));
    }
}
