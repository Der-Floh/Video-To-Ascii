using System.Text.Json;

using VideoToAscii.Exporting;
using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Models;
using VideoToAscii.Rendering;
using VideoToAscii.Repositories;
using VideoToAscii.Services;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Services;

public sealed class ExportServiceTests : IClassFixture<FlashAndBeepClips>, IDisposable
{
    private readonly FlashAndBeepClips _clips;
    private readonly TemporaryDirectory _directory = new();
    private readonly RecordedProgress _progress = new();
    private readonly ExportService _service;

    public ExportServiceTests(FlashAndBeepClips clips)
    {
        _clips = clips;
        var repository = new FFmpegMediaRepository(FFmpegLocator.ForCurrentEnvironment());
        _service = new ExportService(
            repository,
            new VideoSettingsFactory(new FrameRendererCatalog([new FilledAsciiRenderer()])),
            new FrameDecoderFactory(repository),
            new FrameExporterFactory(),
            new FakeTerminal());
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Exports_the_chosen_part_size_and_frame_rate()
    {
        var options = CreateOptions("video.json") with { Size = new CellSize(32, 40), FrameRate = new FrameRate(10, 1), Start = TimeSpan.FromSeconds(4) };

        var report = await _service.ExportAsync(options, _progress, CancellationToken);

        var frames = JsonSerializer.Deserialize<string[][]>(await File.ReadAllBytesAsync(options.OutputPath, CancellationToken))!;
        Assert.Equal(20, report.FrameCount);
        Assert.Equal(20, frames.Length);
        Assert.All(frames, rows => Assert.Equal(9, rows.Length));
        Assert.Equal(1, _progress.Last);
    }

    [Theory]
    [InlineData(0, 4, 1000)]
    [InlineData(3, 1, 3)]
    public async Task Limits_the_colors_of_every_frame(int maximumColors, int fewestExpected, int mostExpected)
    {
        var options = CreateOptions("video.json") with { FilePath = _clips.Colorful, MaximumColors = maximumColors };

        await _service.ExportAsync(options, _progress, CancellationToken);

        var frames = JsonSerializer.Deserialize<string[][]>(await File.ReadAllBytesAsync(options.OutputPath, CancellationToken))!;
        Assert.All(frames, rows => Assert.InRange(CountColors(rows), fewestExpected, mostExpected));
    }

    private static int CountColors(string[] rows) =>
        rows.SelectMany(row => row.Split('\e')).Where(sequence => sequence.StartsWith("[38;2;")).Select(sequence => sequence.Split('m')[0]).Distinct().Count();

    [Fact]
    public async Task Refuses_to_overwrite_the_video_itself()
    {
        await AssertRefusesToWriteTo(_clips.Aligned);

        if (OperatingSystem.IsWindows())
            await AssertRefusesToWriteTo(_clips.Aligned.ToUpperInvariant());
        else
            await AssertRefusesToWriteTo(File.CreateSymbolicLink(_directory.GetPath("link.txt"), _clips.Aligned).FullName);
    }

    [Fact]
    public async Task Exports_videos_from_folders_with_international_names()
    {
        var folder = Directory.CreateDirectory(_directory.GetPath("电影集 – Übung"));
        var video = Path.Combine(folder.FullName, "clip.mkv");
        File.Copy(_clips.Silent, video);

        var report = await _service.ExportAsync(CreateOptions("video.txt") with { FilePath = video }, _progress, CancellationToken);

        Assert.InRange(report.FrameCount, 179, 181);
    }

    [Fact]
    public async Task Explains_why_a_file_cannot_be_written()
    {
        var options = CreateOptions(Path.Combine("missing-directory", "video.txt"));

        var exception = await Assert.ThrowsAsync<VideoToAsciiException>(() => _service.ExportAsync(options, _progress, CancellationToken));

        Assert.StartsWith("Could not write the output file: ", exception.Message);
    }

    [Fact]
    public async Task Rejects_a_start_position_after_the_end()
    {
        var options = CreateOptions("video.txt") with { Start = TimeSpan.FromMinutes(1) };

        var exception = await Assert.ThrowsAsync<VideoToAsciiException>(() => _service.ExportAsync(options, _progress, CancellationToken));

        Assert.Equal("The start position is after the end of the video (00:00:06).", exception.Message);
    }

    private async Task AssertRefusesToWriteTo(string outputPath)
    {
        var options = CreateOptions("ignored") with { OutputPath = outputPath };

        await Assert.ThrowsAsync<VideoToAsciiException>(() => _service.ExportAsync(options, _progress, CancellationToken));

        Assert.True(new FileInfo(_clips.Aligned).Length > 0);
    }

    private ExportOptions CreateOptions(string fileName) => new()
    {
        FilePath = _clips.Aligned,
        OutputPath = _directory.GetPath(fileName),
        Strategy = "filled-ascii",
        UseHardwareDecoding = false,
    };

    private sealed class RecordedProgress : IProgress<double>
    {
        public double Last { get; private set; }

        public void Report(double value) => Last = value;
    }
}
