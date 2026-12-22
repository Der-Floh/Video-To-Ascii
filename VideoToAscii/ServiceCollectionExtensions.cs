using Microsoft.Extensions.DependencyInjection;

using VideoToAscii.Cli;
using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Infrastructure.Timing;
using VideoToAscii.Playback;
using VideoToAscii.Rendering;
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
            .AddSingleton<IExportService, ExportService>()
            .AddFrameRenderers()
            .AddSingleton<ITerminal, ConsoleTerminal>()
            .AddFrameTimer()
            .AddSingleton(TimeProvider.System);

        private IServiceCollection AddFrameRenderers() => services
            .AddSingleton<IFrameRenderer, FilledAsciiRenderer>()
            .AddSingleton<IFrameRenderer, AsciiColorRenderer>()
            .AddSingleton<IFrameRenderer, JustAsciiRenderer>()
            .AddSingleton<IFrameRenderer, HalfBlockRenderer>()
            .AddSingleton<FrameRendererCatalog>();

        private IServiceCollection AddFrameTimer() => OperatingSystem.IsWindows()
            ? services.AddSingleton<IFrameTimer, WindowsFrameTimer>()
            : services.AddSingleton<IFrameTimer, SleepingFrameTimer>();
    }
}
