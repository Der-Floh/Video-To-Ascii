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
    VideoSettingsFactory videoSettings,
    IFrameSourceFactory frameSources,
    AudioStreamSelector audioStreams,
    IAudioOutputFactory audioOutputs,
    IPlayerInput input,
    ITerminal terminal,
    IFrameTimer timer,
    TimeProvider time) : IPlaybackService
{
    public async Task<PlaybackReport> PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        if (!terminal.IsInteractive)
            throw new VideoToAsciiException("Playback needs a terminal. Use --output to write to a file instead.");

        var media = await repository.GetInfoAsync(options.FilePath, cancellationToken);
        var settings = videoSettings.Create(media, options) with
        {
            Buffer = options.Buffer,
            MaximumSize = options.Size,
            ReservedRows = options.ShowStatistics ? StatisticsLine.Height : 0,
        };

        var report = await Task.Factory.StartNew(
            () => Play(settings, options, cancellationToken), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        cancellationToken.ThrowIfCancellationRequested();
        return report;
    }

    private PlaybackReport Play(VideoSettings settings, PlaybackOptions options, CancellationToken cancellationToken)
    {
        var statistics = new PlaybackStatistics();
        var statisticsLine = options.ShowStatistics ? new StatisticsLine(terminal, time, statistics) : null;
        var volume = new VolumeControl(options.Volume);
        var sound = CreateSound(settings.Media, options, volume);
        IPlaybackClockFactory clocks = sound is null ? new SystemClockFactory(time) : sound;
        TimeSpan? loopTo = options.Loop ? options.Start : null;

        input.StartListening();

        using (terminal.EnterFullScreen())
        using (var video = new VideoTrack(frameSources, terminal, time, settings, statistics, options.Start))
        using (var playhead = new Playhead(clocks, options.Start))
        {
            var controls = new PlayerControls(input, playhead, volume, settings.Media.Duration);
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

    private static string? DescribeMissingSound(PlaybackOptions options, AudioClockFactory? sound) => sound switch
    {
        null when options.WithAudio => "The file has no sound.",
        { HasSoundDevice: false } => "Played without sound because no sound device was found.",
        _ => null,
    };
}
