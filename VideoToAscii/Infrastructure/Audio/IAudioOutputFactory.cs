namespace VideoToAscii.Infrastructure.Audio;

internal delegate int AudioSampleReader(Span<byte> buffer);

internal interface IAudioOutputFactory
{
    IAudioOutput? TryOpen(AudioSampleReader readSamples);
}
