using VideoToAscii.Exporting;
using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;

namespace VideoToAscii.Services;

internal sealed class ExportService(
    IMediaRepository repository,
    VideoSettingsFactory videoSettings,
    FrameDecoderFactory decoders,
    IFrameExporterFactory exporters,
    ITerminal terminal) : IExportService
{
    public async Task<ExportReport> ExportAsync(ExportOptions options, IProgress<double> progress, CancellationToken cancellationToken)
    {
        if (IsSameFile(options.OutputPath, options.FilePath))
            throw new VideoToAsciiException("The output file must not be the video itself.");

        var media = await repository.GetInfoAsync(options.FilePath, cancellationToken);
        var settings = videoSettings.Create(media, options);

        try
        {
            var frameCount = await Task.Run(() => Export(settings, options, progress, cancellationToken), cancellationToken);
            return new ExportReport(options.OutputPath, frameCount, new FileInfo(options.OutputPath).Length);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new VideoToAsciiException($"Could not write the output file: {exception.Message}");
        }
    }

    private static bool IsSameFile(string first, string second)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return ResolveLinks(first).Equals(ResolveLinks(second), comparison);

        static string ResolveLinks(string path) =>
            (File.Exists(path) ? File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName : null) ?? Path.GetFullPath(path);
    }

    private long Export(VideoSettings settings, ExportOptions options, IProgress<double> progress, CancellationToken cancellationToken)
    {
        var layout = settings.LayoutFor(options.Size ?? terminal.Size);
        var format = new FrameFormat(layout.Cells, settings.FrameRate, settings.Renderer.Colors);
        var expectedFrameCount = (settings.Media.Duration - options.Start) / settings.FrameRate.FrameDuration;

        using var decoder = decoders.OpenAt(options.Start, layout, settings);
        using var exporter = exporters.Create(options.OutputPath, format);
        var frame = decoder.CreateFrame();
        var frameCount = 0L;

        while (decoder.TryDecodeInto(frame))
        {
            cancellationToken.ThrowIfCancellationRequested();
            exporter.Write(frame);
            frameCount++;

            if (expectedFrameCount is { } expected)
                progress.Report(Math.Min(frameCount / expected, 1));
        }

        return frameCount;
    }
}
