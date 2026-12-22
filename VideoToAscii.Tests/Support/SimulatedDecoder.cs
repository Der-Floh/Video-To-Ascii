using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;

namespace VideoToAscii.Tests.Support;

internal sealed class SimulatedDecoder(TimeProvider time, int frameCount, Func<int, TimeSpan> decodingTimeOfFrame) : IFrameSourceFactory
{
    public int FrameCount => frameCount;

    public List<(TimeSpan Start, FrameLayout Layout)> Openings { get; } = [];

    public IFrameSource OpenAt(TimeSpan start, FrameLayout layout, VideoSettings settings)
    {
        Openings.Add((start, layout));
        var firstIndex = (int)Math.Floor((start / settings.FrameRate.FrameDuration) + 1e-6);
        return new Source(this, firstIndex, layout, settings);
    }

    private sealed class Source(SimulatedDecoder decoder, int firstIndex, FrameLayout layout, VideoSettings settings) : IFrameSource
    {
        private readonly Queue<AsciiFrame> _decoded = [];
        private int _nextIndex = firstIndex;
        private DateTimeOffset _busyUntil = decoder.Now + decoder.DecodingTimeOf(firstIndex);

        public int Count
        {
            get
            {
                DecodeUntilNow();
                return _decoded.Count;
            }
        }

        public int Capacity => settings.BufferedFrames;

        public bool HasEnded
        {
            get
            {
                DecodeUntilNow();
                return _nextIndex >= decoder.FrameCount;
            }
        }

        public bool TryTake([NotNullWhen(true)] out AsciiFrame? frame)
        {
            DecodeUntilNow();
            return _decoded.TryDequeue(out frame);
        }

        public void Recycle(AsciiFrame frame)
        {
        }

        public void Dispose()
        {
        }

        private void DecodeUntilNow()
        {
            while (_nextIndex < decoder.FrameCount && _decoded.Count < Capacity && _busyUntil <= decoder.Now)
            {
                _decoded.Enqueue(Frames.Filled(layout.Cells, new Cell('█'), settings.FrameRate.TimeOf(_nextIndex)));
                _nextIndex++;
                _busyUntil = decoder.Now + decoder.DecodingTimeOf(_nextIndex);
            }
        }
    }

    private DateTimeOffset Now => time.GetUtcNow();

    private TimeSpan DecodingTimeOf(int index) => decodingTimeOfFrame(index);
}
