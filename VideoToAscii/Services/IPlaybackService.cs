using VideoToAscii.Models;

namespace VideoToAscii.Services;

internal interface IPlaybackService
{
    Task<PlaybackReport> PlayAsync(PlaybackOptions options, CancellationToken cancellationToken);
}
