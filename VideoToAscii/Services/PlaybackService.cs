using VideoToAscii.Models;
using VideoToAscii.Repositories;

namespace VideoToAscii.Services;

internal sealed class PlaybackService(IMediaRepository repository) : IPlaybackService
{
    public async Task PlayAsync(PlaybackOptions options, CancellationToken cancellationToken)
    {
        await repository.GetInfoAsync(options.FilePath, cancellationToken);
        throw new VideoToAsciiException("Playback is not available yet.");
    }
}
