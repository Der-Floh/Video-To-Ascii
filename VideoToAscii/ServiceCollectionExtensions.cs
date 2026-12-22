using Microsoft.Extensions.DependencyInjection;

using VideoToAscii.Cli;
using VideoToAscii.Exporting;
using VideoToAscii.Infrastructure.Audio;
using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Infrastructure.Input;
using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Infrastructure.Timing;
using VideoToAscii.Localization;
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
            .AddSingleton<Application>()
            .AddSingleton<VideoToAsciiCommand>()
            .AddSingleton(_ => FFmpegLocator.ForCurrentEnvironment())
            .AddSingleton<IMediaRepository, FFmpegMediaRepository>()
            .AddSingleton<IPlaybackService, PlaybackService>()
            .AddSingleton<IExportService, ExportService>()
            .AddSingleton<IFrameExporterFactory, FrameExporterFactory>()
            .AddSingleton<IFrameSourceFactory, FramePrebufferFactory>()
            .AddFrameRenderers()
            .AddAudio()
            .AddSingleton<ITerminal, ConsoleTerminal>()
            .AddSingleton<IConsoleWindow, ConsoleWindow>()
            .AddSingleton<IPlayerInput, KeyboardInput>()
            .AddFrameTimer()
            .AddSingleton(TimeProvider.System);

        private IServiceCollection AddFrameRenderers() => services
            .AddSingleton<IFrameRenderer, FilledAsciiRenderer>()
            .AddSingleton<IFrameRenderer, AsciiColorRenderer>()
            .AddSingleton<IFrameRenderer, JustAsciiRenderer>()
            .AddSingleton<IFrameRenderer, HalfBlockRenderer>()
            .AddSingleton<FrameRendererCatalog>()
            .AddSingleton<VideoSettingsFactory>()
            .AddSingleton<FrameDecoderFactory>();

        private IServiceCollection AddAudio()
        {
            services
                .AddSingleton<ISystemLanguage, SystemLanguage>()
                .AddSingleton<AudioStreamSelector>();

            return OperatingSystem.IsWindows()
                ? services.AddSingleton<IAudioOutputFactory, WinMmAudioOutput.Factory>()
                : services.AddSingleton<IAudioOutputFactory, AlsaAudioOutput.Factory>();
        }

        private IServiceCollection AddFrameTimer() => OperatingSystem.IsWindows()
            ? services.AddSingleton<IFrameTimer, WindowsFrameTimer>()
            : services.AddSingleton<IFrameTimer, SleepingFrameTimer>();
    }
}
