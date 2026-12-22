using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class AdaptiveTolerance(TimeSpan frameDuration)
{
    public const int Minimum = ColorTolerance.Unnoticeable;
    public const int Maximum = 32;

    private const double Smoothing = 0.2;
    private const double TooSlow = 0.75;
    private const double Comfortable = 0.35;

    private double _averageLoad;

    public int Value { get; private set; } = Minimum;

    public void Record(TimeSpan writeDuration)
    {
        _averageLoad += Smoothing * ((writeDuration / frameDuration) - _averageLoad);

        if (_averageLoad > TooSlow)
            Value = Math.Min(Value + 2, Maximum);
        else if (_averageLoad < Comfortable)
            Value = Math.Max(Value - 1, Minimum);
    }
}
