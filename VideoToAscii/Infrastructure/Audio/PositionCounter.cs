using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Audio;

internal sealed class PositionCounter
{
    private const int LargestCorrection = AudioFormat.BytesPerSecond;

    private uint _lastReading;

    public long Total { get; private set; }

    public void Update(uint reading)
    {
        var stepAcrossOverflow = unchecked((int)(reading - _lastReading));
        var hasRestarted = stepAcrossOverflow < -LargestCorrection;

        Total += hasRestarted ? reading : stepAcrossOverflow;
        _lastReading = reading;
    }
}
