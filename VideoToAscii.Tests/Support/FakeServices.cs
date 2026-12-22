using VideoToAscii.Models;
using VideoToAscii.Services;

namespace VideoToAscii.Tests.Support;

internal sealed class FakePlaybackService(Exception? failure = null) : IPlaybackService
{
    public PlaybackOptions? ReceivedOptions { get; private set; }

    public Task PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        ReceivedOptions = options;
        return failure is null ? Task.CompletedTask : Task.FromException(failure);
    }
}

internal sealed class FakeExportService : IExportService
{
    public ExportOptions? ReceivedOptions { get; private set; }

    public Task ExportAsync(ExportOptions options, CancellationToken cancellationToken)
    {
        ReceivedOptions = options;
        return Task.CompletedTask;
    }
}
