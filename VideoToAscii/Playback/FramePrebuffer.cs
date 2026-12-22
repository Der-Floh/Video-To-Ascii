using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;
using VideoToAscii.Rendering;

namespace VideoToAscii.Playback;

internal sealed class FramePrebuffer : IFrameSource
{
    private readonly FrameDecoder _decoder;
    private readonly BlockingCollection<AsciiFrame> _frames;
    private readonly ConcurrentBag<AsciiFrame> _recycledFrames = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _producer;

    public FramePrebuffer(FrameDecoder decoder, int capacity)
    {
        _decoder = decoder;
        _frames = new BlockingCollection<AsciiFrame>(capacity);
        _producer = Task.Factory.StartNew(
            Produce, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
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
        _decoder.Dispose();
        _producer.ContinueWith(_ =>
        {
            _frames.Dispose();
            _stopping.Dispose();
        }, TaskScheduler.Default);
    }

    private void Produce()
    {
        try
        {
            while (TakeRecycledOrNewFrame() is var frame && _decoder.TryDecodeInto(frame))
                _frames.Add(frame, _stopping.Token);
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
        {
        }
        finally
        {
            _frames.CompleteAdding();
        }
    }

    private AsciiFrame TakeRecycledOrNewFrame() =>
        _recycledFrames.TryTake(out var recycled) ? recycled : _decoder.CreateFrame();
}
