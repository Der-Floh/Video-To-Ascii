using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Localization;
using VideoToAscii.Models;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;

namespace VideoToAscii.Services;

internal sealed class PlaybackService(
    IMediaRepository repository,
    IFrameSourceFactory frameSources,
    FrameRendererCatalog renderers,
    AudioStreamSelector audioStreams,
    IAudioOutputFactory audioOutputs,
    IPlayerInput input,
    ITerminal terminal,
    IFrameTimer timer,
    TimeProvider time) : IPlaybackService
{
    private static readonly FrameRate HighestDefaultFrameRate = new(60, 1);

    public async Task<PlaybackReport> PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        if (!terminal.IsInteractive)
            throw new VideoToAsciiException("Playback needs a terminal. Use --output to write to a file instead.");

        var media = await repository.GetInfoAsync(options.FilePath, cancellationToken);
        if (options.Start >= media.Duration)
            throw new VideoToAsciiException($"The start position is after the end of the video ({media.Duration:hh\\:mm\\:ss}).");

        var report = await Task.Factory.StartNew(
            () => Play(media, options, cancellationToken), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        cancellationToken.ThrowIfCancellationRequested();
        return report;
    }

    private PlaybackReport Play(MediaInfo media, PlaybackOptions options, CancellationToken cancellationToken)
    {
        var statistics = new PlaybackStatistics();
        var statisticsLine = options.ShowStatistics ? new StatisticsLine(terminal, time, statistics) : null;
        var volume = new VolumeControl(options.Volume);
        var sound = CreateSound(media, options, volume);
        IPlaybackClockFactory clocks = sound is null ? new SystemClockFactory(time) : sound;
        TimeSpan? loopTo = options.Loop ? options.Start : null;

        input.StartListening();

        using (terminal.EnterFullScreen())
        using (var video = new VideoTrack(frameSources, terminal, time, CreateVideoSettings(media, options), statistics, options.Start))
        using (var playhead = new Playhead(clocks, options.Start))
        {
            var controls = new PlayerControls(input, playhead, volume, media.Duration);
            new PlaybackSession(video, playhead, controls, timer, statisticsLine, loopTo).Run(cancellationToken);
        }

        return new PlaybackReport(
            statistics.ShownFrames,
            statistics.DroppedFrames,
            statistics.AverageDelay,
            statistics.LongestDelay,
            statistics.AverageKibibytesPerFrame,
            DescribeMissingSound(options, sound));
    }

    private AudioClockFactory? CreateSound(MediaInfo media, PlaybackOptions options, VolumeControl volume) =>
        options.WithAudio && audioStreams.Select(media.AudioStreams) is { } stream
            ? new AudioClockFactory(repository, audioOutputs, time, volume, media, stream)
            : null;

    private VideoSettings CreateVideoSettings(MediaInfo media, PlaybackOptions options) => new(
        media,
        renderers.Get(options.Strategy),
        options.FrameRate ?? FrameRate.Min(media.Video.FrameRate, HighestDefaultFrameRate),
        options.Buffer,
        options.Size,
        options.ShowStatistics ? StatisticsLine.Height : 0,
        options.UseHardwareDecoding);

    private static string? DescribeMissingSound(PlaybackOptions options, AudioClockFactory? sound) => sound switch
    {
        null when options.WithAudio => "The file has no sound.",
        { HasSoundDevice: false } => "Played without sound because no sound device was found.",
        _ => null,
    };
}
