using System.CommandLine;

using VideoToAscii.Cli;
using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Rendering;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Cli;

public sealed class ApplicationTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly string _video;

    public ApplicationTests() => _video = _directory.CreateFile("video.mp4");

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Keeps_a_window_opened_from_the_desktop_readable_after_an_error()
    {
        var failing = new FakePlaybackService(new VideoToAsciiException("ffmpeg was not found"));

        Assert.True(await WaitsForKeyAsync(failing, closesWithProgram: true, _video));
        Assert.False(await WaitsForKeyAsync(failing, closesWithProgram: false, _video));
    }

    [Fact]
    public async Task Closes_the_window_after_successful_playback() =>
        Assert.False(await WaitsForKeyAsync(new FakePlaybackService(), closesWithProgram: true, _video));

    [Fact]
    public async Task Keeps_the_help_readable_after_a_double_click() =>
        Assert.True(await WaitsForKeyAsync(new FakePlaybackService(), closesWithProgram: true));

    [Fact]
    public async Task Never_blocks_scripts_that_use_options() =>
        Assert.False(await WaitsForKeyAsync(new FakePlaybackService(), closesWithProgram: true, "-f", "missing.mp4"));

    private static async Task<bool> WaitsForKeyAsync(FakePlaybackService playback, bool closesWithProgram, params string[] arguments)
    {
        var window = new FakeWindow { ClosesWithProgram = closesWithProgram };
        var command = new VideoToAsciiCommand(playback, new FakeExportService(), new FrameRendererCatalog([new HalfBlockRenderer()]));

        await new Application(command, window).RunAsync(
            arguments, new InvocationConfiguration { Output = TextWriter.Null, Error = TextWriter.Null });

        return window.HasWaitedForKey;
    }

    private sealed class FakeWindow : IConsoleWindow
    {
        public bool ClosesWithProgram { get; init; }

        public bool HasWaitedForKey { get; private set; }

        public void WaitForKey() => HasWaitedForKey = true;
    }
}
