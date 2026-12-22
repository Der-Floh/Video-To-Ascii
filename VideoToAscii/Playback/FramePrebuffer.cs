using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;

namespace VideoToAscii.Playback;

internal sealed class FramePrebuffer : IFrameSource
{
    private readonly IMediaStream _video;
    private readonly IFrameRenderer _renderer;
    private readonly FrameLayout _layout;
    private readonly BlockingCollection<AsciiFrame> _frames;
    private readonly ConcurrentBag<AsciiFrame> _recycledFrames = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _producer;

    public FramePrebuffer(
        IMediaStream video, IFrameRenderer renderer, FrameLayout layout, FrameRate frameRate, TimeSpan start, int capacity)
    {
        _video = video;
        _renderer = renderer;
        _layout = layout;
        _frames = new BlockingCollection<AsciiFrame>(capacity);
        _producer = Task.Factory.StartNew(
            () => Produce(frameRate, start), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public int Count => _frames.Count;

    public int Capacity => _frames.BoundedCapacity;

    public bool HasEnded => _frames.IsAddingCompleted;

    public bool TryTake([NotNullWhen(true)] out AsciiFrame? frame)
    {
        if (_frames.TryTake(out frame))
            return true;

        if (_frames.IsCompleted)
            _producer.GetAwaiter().GetResult();

        return false;
    }

    public void Recycle(AsciiFrame frame) => _recycledFrames.Add(frame);

    public void Dispose()
    {
        _stopping.Cancel();
        _video.Dispose();
        _producer.ContinueWith(_ =>
        {
            _frames.Dispose();
            _stopping.Dispose();
        }, TaskScheduler.Default);
    }

    private void Produce(FrameRate frameRate, TimeSpan start)
    {
        try
        {
            var pixels = new byte[_layout.Pixels.ByteCount];

            for (var index = 0L; _video.ReadUntilFull(pixels) == pixels.Length; index++)
            {
                var frame = _recycledFrames.TryTake(out var recycled) ? recycled : new AsciiFrame(_layout.Cells);
                _renderer.Render(pixels, frame);
                frame.Timestamp = start + frameRate.TimeOf(index);
                _frames.Add(frame, _stopping.Token);
            }
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
        }
        finally
        {
            _frames.CompleteAdding();
        }
    }
}
