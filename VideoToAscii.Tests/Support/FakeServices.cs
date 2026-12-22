using VideoToAscii.Models;
using VideoToAscii.Services;

namespace VideoToAscii.Tests.Support;

internal sealed class FakePlaybackService(Exception? failure = null, string? warning = null) : IPlaybackService
{
    public PlaybackOptions? ReceivedOptions { get; private set; }

    public Task<PlaybackReport> PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        ReceivedOptions = options;
        return failure is null
            ? Task.FromResult(new PlaybackReport(300, 2, TimeSpan.FromMilliseconds(1.5), TimeSpan.FromMilliseconds(9), 24, warning))
            : Task.FromException<PlaybackReport>(failure);
    }
}

internal sealed class FakeExportService : IExportService
{
    public ExportOptions? ReceivedOptions { get; private set; }

    public Task<ExportReport> ExportAsync(ExportOptions options, IProgress<double> progress, CancellationToken cancellationToken)
    {
        ReceivedOptions = options;
        progress.Report(0.5);
        return Task.FromResult(new ExportReport(options.OutputPath, FrameCount: 300, ByteCount: 3 * 1024 * 1024));
    }
}
