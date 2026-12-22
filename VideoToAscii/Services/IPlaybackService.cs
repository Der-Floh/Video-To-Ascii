using VideoToAscii.Models;

namespace VideoToAscii.Services;

internal interface IPlaybackService
{
    Task PlayAsync(PlaybackOptions options, CancellationToken cancellationToken);
}
