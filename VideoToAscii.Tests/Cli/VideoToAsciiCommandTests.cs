using System.CommandLine;

using VideoToAscii.Cli;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Cli;

public sealed class VideoToAsciiCommandTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly FakePlaybackService _playback = new();
    private readonly FakeExportService _export = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly string _video;

    public VideoToAsciiCommandTests() => _video = _directory.CreateFile("video.mp4");

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Shows_help_without_arguments()
    {
        Assert.Equal(ExitCodes.Success, await InvokeAsync());
        Assert.Contains("--strategy", _output.ToString());
        Assert.Null(_playback.ReceivedOptions);
    }

    [Theory]
    [InlineData("-f")]
    [InlineData("--file")]
    public async Task Plays_silently_with_filled_ascii_by_default(string fileAlias)
    {
        Assert.Equal(ExitCodes.Success, await InvokeAsync(fileAlias, _video));

        Assert.NotNull(_playback.ReceivedOptions);
        Assert.Equal(_video, _playback.ReceivedOptions.FilePath);
        Assert.Equal("filled-ascii", _playback.ReceivedOptions.Strategy);
        Assert.False(_playback.ReceivedOptions.WithAudio);
    }

    [Theory]
    [InlineData("-s", "just-ascii")]
    [InlineData("--strategy", "ascii-color")]
    [InlineData("--strat", "filled-ascii")]
    public async Task Accepts_every_strategy_alias(string alias, string strategy)
    {
        await InvokeAsync("-f", _video, alias, strategy);

        Assert.Equal(strategy, _playback.ReceivedOptions?.Strategy);
    }

    [Theory]
    [InlineData(true, "-a")]
    [InlineData(true, "--audio")]
    [InlineData(true, "--with-audio")]
    [InlineData(true, "-a", "true")]
    [InlineData(false, "-a", "false")]
    public async Task Accepts_every_audio_form(bool expected, params string[] audioArguments)
    {
        await InvokeAsync(["-f", _video, .. audioArguments]);

        Assert.Equal(expected, _playback.ReceivedOptions?.WithAudio);
    }

    [Theory]
    [InlineData("-o")]
    [InlineData("--out")]
    [InlineData("--output")]
    public async Task Exports_when_an_output_file_is_given(string alias)
    {
        var target = _directory.GetPath("result.json");

        await InvokeAsync("-f", _video, alias, target);

        Assert.Equal(target, _export.ReceivedOptions?.OutputPath);
        Assert.Null(_playback.ReceivedOptions);
    }

    [Theory]
    [InlineData("-f", "missing.mp4")]
    [InlineData("-s", "just-ascii")]
    public async Task Rejects_a_missing_file(params string[] arguments)
    {
        Assert.Equal(ExitCodes.Failure, await InvokeAsync(arguments));
        Assert.Null(_playback.ReceivedOptions);
    }

    [Fact]
    public async Task Rejects_an_unknown_strategy()
    {
        Assert.Equal(ExitCodes.Failure, await InvokeAsync("-f", _video, "-s", "watercolor"));
        Assert.Null(_playback.ReceivedOptions);
    }

    [Fact]
    public async Task Reports_known_errors_with_a_failing_exit_code()
    {
        var failing = new FakePlaybackService(new VideoToAsciiException("no such codec"));

        Assert.Equal(ExitCodes.Failure, await InvokeAsync(failing, "-f", _video));
        Assert.Equal($"Error: no such codec{Environment.NewLine}", _error.ToString());
    }

    private Task<int> InvokeAsync(params string[] arguments) => InvokeAsync(_playback, arguments);

    private Task<int> InvokeAsync(FakePlaybackService playback, params string[] arguments) =>
        new VideoToAsciiCommand(playback, _export).InvokeAsync(
            arguments,
            new InvocationConfiguration { Output = _output, Error = _error });
}
