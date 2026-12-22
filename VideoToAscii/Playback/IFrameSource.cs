using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;

namespace VideoToAscii.Playback;

internal interface IFrameSource : IDisposable
{
    int Count { get; }

    int Capacity { get; }

    bool HasEnded { get; }

    bool TryTake([NotNullWhen(true)] out AsciiFrame? frame);

    void Recycle(AsciiFrame frame);
}
