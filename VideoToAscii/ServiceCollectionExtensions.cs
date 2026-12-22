using Microsoft.Extensions.DependencyInjection;

using VideoToAscii.Cli;
using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Repositories;
using VideoToAscii.Services;

namespace VideoToAscii;

internal static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddVideoToAscii() => services
            .AddSingleton<VideoToAsciiCommand>()
            .AddSingleton(_ => FFmpegLocator.ForCurrentEnvironment())
            .AddSingleton<IMediaRepository, FFmpegMediaRepository>()
            .AddSingleton<IPlaybackService, PlaybackService>()
            .AddSingleton<IExportService, ExportService>();
    }
}
