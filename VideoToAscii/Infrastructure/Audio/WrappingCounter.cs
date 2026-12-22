namespace VideoToAscii.Infrastructure.Audio;

internal sealed class WrappingCounter
{
    private long _lastReading;

    public long Total { get; private set; }

    public void Update(long reading)
    {
        var hasWrapped = reading < _lastReading;
        Total += hasWrapped ? reading : reading - _lastReading;
        _lastReading = reading;
    }
}
