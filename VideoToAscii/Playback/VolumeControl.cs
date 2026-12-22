using System.Runtime.InteropServices;

namespace VideoToAscii.Playback;

internal sealed class VolumeControl(int level)
{
    private const int MaximumLevel = 100;
    private const double PerceptualExponent = 3;

    private volatile int _level = Math.Clamp(level, 0, MaximumLevel);
    private volatile bool _isMuted;

    public int Level => _level;

    public bool IsMuted => _isMuted;

    public void ChangeBy(int difference)
    {
        _level = Math.Clamp(_level + difference, 0, MaximumLevel);
        _isMuted = false;
    }

    public void ToggleMute() => _isMuted = !_isMuted;

    public void ApplyTo(Span<byte> pcmSamples)
    {
        var gain = _isMuted ? 0 : (float)Math.Pow((double)_level / MaximumLevel, PerceptualExponent);
        if (gain >= 1)
            return;

        foreach (ref var sample in MemoryMarshal.Cast<byte, short>(pcmSamples))
            sample = (short)(sample * gain);
    }
}
