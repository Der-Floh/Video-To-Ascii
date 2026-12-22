using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;

namespace VideoToAscii.Services;

internal sealed class PlaybackService(
    IMediaRepository repository, FrameRendererCatalog renderers, ITerminal terminal, IFrameTimer timer, TimeProvider time) : IPlaybackService
{
    private static readonly FrameRate HighestDefaultFrameRate = new(60, 1);

    public async Task PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        if (!terminal.IsInteractive)
            throw new VideoToAsciiException("Playback needs a terminal. Use --output to write to a file instead.");

        var media = await repository.GetInfoAsync(options.FilePath, cancellationToken);
        var settings = new VideoSettings(
            media,
            renderers.Get(options.Strategy),
            options.FrameRate ?? FrameRate.Min(media.Video.FrameRate, HighestDefaultFrameRate),
            options.Buffer,
            options.Size,
            options.UseHardwareDecoding);

        await Task.Factory.StartNew(
            () => Play(settings, cancellationToken), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        cancellationToken.ThrowIfCancellationRequested();
    }

    private void Play(VideoSettings settings, CancellationToken cancellationToken)
    {
        using var fullScreen = terminal.EnterFullScreen();
        using var clock = new SystemClock(time, TimeSpan.Zero);
        using var video = new VideoTrack(repository, terminal, time, settings, new PlaybackStatistics(), TimeSpan.Zero);

        new PlaybackSession(video, clock, timer).Run(cancellationToken);
    }
}
