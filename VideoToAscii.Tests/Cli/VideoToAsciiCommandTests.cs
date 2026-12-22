using System.CommandLine;

using VideoToAscii.Cli;
using VideoToAscii.Models;
using VideoToAscii.Rendering;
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

    private static FrameRendererCatalog Renderers => new([new FilledAsciiRenderer(), new AsciiColorRenderer(), new JustAsciiRenderer(), new HalfBlockRenderer()]);

    public VideoToAsciiCommandTests() => _video = _directory.CreateFile("video.mp4");

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Shows_help_without_arguments()
    {
        Assert.Equal(ExitCodes.Success, await InvokeAsync());
        Assert.Contains("--strategy", _output.ToString());
        Assert.Null(_playback.ReceivedOptions);
    }

    [Fact]
    public async Task Plays_a_bare_path_with_sound_and_half_blocks()
    {
        Assert.Equal(ExitCodes.Success, await InvokeAsync(_video));

        Assert.NotNull(_playback.ReceivedOptions);
        Assert.Equal(_video, _playback.ReceivedOptions.FilePath);
        Assert.Equal("half-block", _playback.ReceivedOptions.Strategy);
        Assert.Equal(0, _playback.ReceivedOptions.MaximumColors);
        Assert.True(_playback.ReceivedOptions.WithAudio);
    }

    [Theory]
    [InlineData("-f", "{video}")]
    [InlineData("--file", "{video}")]
    [InlineData("-a", "{video}")]
    [InlineData("--stats", "--loop", "{video}")]
    [InlineData("{video}", "-a", "-s", "half-block", "--stats")]
    [InlineData("-s", "just-ascii", "{video}", "--volume", "50")]
    public async Task Finds_the_video_anywhere_among_the_options(params string[] arguments)
    {
        Assert.Equal(ExitCodes.Success, await InvokeAsync([.. arguments.Select(argument => argument.Replace("{video}", _video))]));

        Assert.Equal(_video, _playback.ReceivedOptions?.FilePath);
    }

    [Fact]
    public async Task Plays_files_whose_name_starts_with_an_at_sign()
    {
        var video = _directory.CreateFile("@home.mp4");

        Assert.Equal(ExitCodes.Success, await InvokeAsync(Path.GetRelativePath(Environment.CurrentDirectory, video)));

        Assert.Equal(video, _playback.ReceivedOptions?.FilePath);
    }

    [Fact]
    public async Task Rejects_a_video_given_twice()
    {
        Assert.Equal(ExitCodes.Failure, await InvokeAsync(_video, "-f", _video));

        Assert.Null(_playback.ReceivedOptions);
        Assert.Contains("only once", _error.ToString());
    }

    [Fact]
    public async Task Asks_for_a_video_without_burying_the_question_under_the_help()
    {
        Assert.Equal(ExitCodes.Failure, await InvokeAsync("--stats"));

        Assert.StartsWith("Which video?", _error.ToString());
        Assert.Empty(_output.ToString().Trim());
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
    [InlineData(false, "--no-audio")]
    [InlineData(false, "-a", "--no-audio")]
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

        Assert.Equal(ExitCodes.Success, await InvokeAsync("-f", _video, alias, target, "--size", "80x25", "--start", "5", "--colors", "16"));

        Assert.NotNull(_export.ReceivedOptions);
        Assert.Equal(target, _export.ReceivedOptions.OutputPath);
        Assert.Equal(new CellSize(80, 25), _export.ReceivedOptions.Size);
        Assert.Equal(TimeSpan.FromSeconds(5), _export.ReceivedOptions.Start);
        Assert.Equal(16, _export.ReceivedOptions.MaximumColors);
        Assert.Null(_playback.ReceivedOptions);
        Assert.Equal($"Exported 300 frames to {target} (3.0 MiB){Environment.NewLine}", _output.ToString());
        Assert.Contains("|██████████░░░░░░░░░░| 50.0%", _error.ToString());
    }

    [Theory]
    [InlineData("-f", "missing.mp4")]
    [InlineData("missing.mp4")]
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
    public async Task Uses_sensible_video_defaults()
    {
        await InvokeAsync("-f", _video);

        Assert.NotNull(_playback.ReceivedOptions);
        Assert.Null(_playback.ReceivedOptions.FrameRate);
        Assert.Null(_playback.ReceivedOptions.Size);
        Assert.Equal(TimeSpan.FromSeconds(1), _playback.ReceivedOptions.Buffer);
        Assert.True(_playback.ReceivedOptions.UseHardwareDecoding);
    }

    [Fact]
    public async Task Passes_video_options_on()
    {
        await InvokeAsync(_video, "--fps", "23.976", "--size", "160x45", "--buffer", "2.5", "--hwaccel", "none", "--colors", "256");

        Assert.NotNull(_playback.ReceivedOptions);
        Assert.Equal(23.976, _playback.ReceivedOptions.FrameRate?.FramesPerSecond);
        Assert.Equal(new CellSize(160, 45), _playback.ReceivedOptions.Size);
        Assert.Equal(TimeSpan.FromSeconds(2.5), _playback.ReceivedOptions.Buffer);
        Assert.Equal(256, _playback.ReceivedOptions.MaximumColors);
        Assert.False(_playback.ReceivedOptions.UseHardwareDecoding);
    }

    [Fact]
    public async Task Prints_warnings_and_requested_statistics()
    {
        var playback = new FakePlaybackService(warning: "No sound device.");

        await InvokeAsync(playback, "-f", _video, "-a", "--volume", "40", "--stats");

        Assert.Equal(40, playback.ReceivedOptions?.Volume);
        Assert.Contains("No sound device.", _error.ToString());
        Assert.Contains("300 frames shown, 2 dropped. A/V offset: 1.5 ms on average, 9.0 ms at most.", _output.ToString());
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("1:30", 90)]
    [InlineData("1:02:03.5", 3723.5)]
    public async Task Accepts_start_times_as_seconds_or_clock_time(string start, double expectedSeconds)
    {
        await InvokeAsync("-f", _video, "--start", start, "--loop");

        Assert.Equal(expectedSeconds, _playback.ReceivedOptions?.Start.TotalSeconds);
        Assert.True(_playback.ReceivedOptions?.Loop);
    }

    [Theory]
    [InlineData("--start", "soon")]
    [InlineData("--start", "-5")]
    [InlineData("--start", "1::2")]
    [InlineData("--volume", "101")]
    [InlineData("--volume", "loud")]
    [InlineData("--colors", "-1")]
    [InlineData("--colors", "2.5")]
    [InlineData("--colors", "many")]
    [InlineData("--fps", "0")]
    [InlineData("--fps", "fast")]
    [InlineData("--size", "160")]
    [InlineData("--size", "0x45")]
    [InlineData("--size", "-5x45")]
    [InlineData("--buffer", "-1")]
    [InlineData("--buffer", "long")]
    [InlineData("--buffer", "NaN")]
    [InlineData("--hwaccel", "quantum")]
    public async Task Rejects_invalid_values(string option, string value)
    {
        Assert.Equal(ExitCodes.Failure, await InvokeAsync("-f", _video, option, value));
        Assert.Null(_playback.ReceivedOptions);
        Assert.NotEmpty(_error.ToString());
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
        new VideoToAsciiCommand(playback, _export, Renderers).InvokeAsync(
            arguments,
            new InvocationConfiguration { Output = _output, Error = _error });
}
