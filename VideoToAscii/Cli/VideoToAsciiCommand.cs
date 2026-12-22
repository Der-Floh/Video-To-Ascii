using System.CommandLine;
using System.CommandLine.Invocation;
using System.CommandLine.Parsing;

using VideoToAscii.Models;
using VideoToAscii.Rendering;
using VideoToAscii.Services;

namespace VideoToAscii.Cli;

internal sealed class VideoToAsciiCommand
{
    private const string Description = """
        Plays videos in the terminal, using colored characters as pixels

        Keys during playback:
          Space         Pause or continue
          Left, Right   Go back or forward 5 seconds
          Up, Down      Change the volume
          M             Mute or unmute
          Q, Esc        Quit
        """;

    private const string DefaultStrategy = "half-block";
    private const string AutomaticAcceleration = "auto";
    private const string NoAcceleration = "none";

    private readonly IPlaybackService _playback;
    private readonly IExportService _export;
    private readonly RootCommand _root;

    private readonly Argument<FileInfo> _video = new("video")
    {
        Description = "Video file to play",
        Arity = ArgumentArity.ZeroOrOne,
    };

    private readonly Option<FileInfo> _file = new("--file", "-f")
    {
        Description = "Video file to play, same as <video>",
        HelpName = "path",
    };

    private readonly Option<string> _strategy = new("--strategy", "-s", "--strat")
    {
        Description = "Choose a strategy to render the output",
        DefaultValueFactory = _ => DefaultStrategy,
    };

    private readonly Option<FileInfo?> _output = new("--output", "-o", "--out")
    {
        Description = "Export to a file: .txt, .json, .bat, .ps1, .sh or .cast",
        HelpName = "path",
    };

    private readonly Option<bool> _withAudio = new("--with-audio", "-a", "--audio")
    {
        Description = "Play audio track",
        DefaultValueFactory = _ => true,
    };

    private readonly Option<bool> _withoutAudio = new("--no-audio")
    {
        Description = "Play without sound",
    };

    private readonly Option<TimeSpan> _start = new("--start")
    {
        Description = "Start position, for example 90 or 1:30",
        HelpName = "time",
        CustomParser = OptionParsing.ParseTime,
    };

    private readonly Option<bool> _loop = new("--loop")
    {
        Description = "Repeat until stopped",
    };

    private readonly Option<double?> _framesPerSecond = new("--fps")
    {
        Description = "Limit the frame rate [default: source rate, at most 60]",
        HelpName = "number",
        CustomParser = result => OptionParsing.ParseNumber(result, minimum: 0.1, maximum: 240),
    };

    private readonly Option<CellSize?> _size = new("--size")
    {
        Description = "Picture size in characters, for example 120x30 [default: terminal size]",
        HelpName = "columns x rows",
        CustomParser = OptionParsing.ParseSize,
    };

    private readonly Option<int> _colors = new("--colors")
    {
        Description = "Largest number of colors, for example 256 or 16 (0 = as many as the terminal can show)",
        HelpName = "number",
        CustomParser = result => OptionParsing.ParseWholeNumber(result, minimum: 0, maximum: int.MaxValue),
        DefaultValueFactory = _ => 0,
    };

    private readonly Option<double> _buffer = new("--buffer")
    {
        Description = "How many seconds of frames to prepare ahead",
        HelpName = "seconds",
        CustomParser = result => OptionParsing.ParseNumber(result, minimum: 0.1, maximum: 30),
        DefaultValueFactory = _ => 1,
    };

    private readonly Option<string> _hardwareAcceleration = new("--hwaccel")
    {
        Description = "Decode the video on the graphics card if possible",
        DefaultValueFactory = _ => AutomaticAcceleration,
    };

    private readonly Option<int> _volume = new("--volume")
    {
        Description = "Volume from 0 to 100",
        HelpName = "percent",
        CustomParser = result => OptionParsing.ParseWholeNumber(result, minimum: 0, maximum: 100),
        DefaultValueFactory = _ => 100,
    };

    private readonly Option<bool> _statistics = new("--stats")
    {
        Description = "Show audio/video offset, dropped frames and buffer level",
    };

    public VideoToAsciiCommand(IPlaybackService playback, IExportService export, FrameRendererCatalog renderers)
    {
        _playback = playback;
        _export = export;

        _video.AcceptExistingOnly();
        _file.AcceptExistingOnly();
        _strategy.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, renderers.Names);
        _output.AcceptLegalFilePathsOnly();
        _hardwareAcceleration.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, AutomaticAcceleration, NoAcceleration);

        _root = new RootCommand(Description)
        {
            _video,
            _file,
            _strategy,
            _colors,
            _output,
            _withAudio,
            _withoutAudio,
            _volume,
            _start,
            _loop,
            _framesPerSecond,
            _size,
            _buffer,
            _hardwareAcceleration,
            _statistics,
        };
        _root.Validators.Add(RequireOneVideo);
        _root.SetAction(ExecuteAsync);
    }

    public Task<int> InvokeAsync(string[] args, InvocationConfiguration? configuration = null)
    {
        var allowFileNamesWithAtSign = new ParserConfiguration { ResponseFileTokenReplacer = null };
        var arguments = _root.Parse(args is [] ? ["--help"] : args, allowFileNamesWithAtSign);

        if (arguments.Action is ParseErrorAction showError)
            showError.ShowHelp = false;

        return arguments.InvokeAsync(configuration);
    }

    private void RequireOneVideo(CommandResult command)
    {
        var isGivenDirectly = command.GetResult(_video) is { Tokens.Count: > 0 };
        var isGivenAsOption = command.GetResult(_file) is not null;

        if (isGivenDirectly && isGivenAsOption)
            command.AddError("Give the video only once, either directly or with --file.");
        else if (!isGivenDirectly && !isGivenAsOption)
            command.AddError("Which video? Give its path, for example: VideoToAscii video.mp4");
    }

    private async Task<int> ExecuteAsync(ParseResult arguments, CancellationToken cancellationToken)
    {
        try
        {
            if (arguments.GetValue(_output) is { } output)
                await ExportAsync(arguments, output, cancellationToken);
            else
                await PlayAsync(arguments, cancellationToken);

            return ExitCodes.Success;
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            return ExitCodes.Cancelled;
        }
        catch (VideoToAsciiException exception)
        {
            await arguments.InvocationConfiguration.Error.WriteLineAsync($"Error: {exception.Message}");
            return ExitCodes.Failure;
        }
    }

    private async Task PlayAsync(ParseResult arguments, CancellationToken cancellationToken)
    {
        var options = ToPlaybackOptions(arguments);
        var report = await _playback.PlayAsync(options, cancellationToken);

        if (report.Warning is not null)
            await arguments.InvocationConfiguration.Error.WriteLineAsync(report.Warning);

        if (options.ShowStatistics)
            await arguments.InvocationConfiguration.Output.WriteLineAsync(report.ToString());
    }

    private async Task ExportAsync(ParseResult arguments, FileInfo output, CancellationToken cancellationToken)
    {
        var error = arguments.InvocationConfiguration.Error;
        var isLogFile = error == Console.Error && Console.IsErrorRedirected;

        ExportReport report;
        using (var progress = new ProgressBar(isLogFile ? TextWriter.Null : error, TimeProvider.System))
            report = await _export.ExportAsync(ToExportOptions(arguments, output), progress, cancellationToken);

        await arguments.InvocationConfiguration.Output.WriteLineAsync(report.ToString());
    }

    private PlaybackOptions ToPlaybackOptions(ParseResult arguments) => new()
    {
        FilePath = VideoPathFrom(arguments),
        Strategy = arguments.GetRequiredValue(_strategy),
        Start = arguments.GetValue(_start),
        FrameRate = FrameRateFrom(arguments),
        Size = arguments.GetValue(_size),
        MaximumColors = arguments.GetValue(_colors),
        UseHardwareDecoding = UsesHardwareDecoding(arguments),
        WithAudio = arguments.GetValue(_withAudio) && !arguments.GetValue(_withoutAudio),
        Volume = arguments.GetValue(_volume),
        Loop = arguments.GetValue(_loop),
        Buffer = TimeSpan.FromSeconds(arguments.GetValue(_buffer)),
        ShowStatistics = arguments.GetValue(_statistics),
    };

    private ExportOptions ToExportOptions(ParseResult arguments, FileInfo output) => new()
    {
        FilePath = VideoPathFrom(arguments),
        OutputPath = output.FullName,
        Strategy = arguments.GetRequiredValue(_strategy),
        Start = arguments.GetValue(_start),
        FrameRate = FrameRateFrom(arguments),
        Size = arguments.GetValue(_size),
        MaximumColors = arguments.GetValue(_colors),
        UseHardwareDecoding = UsesHardwareDecoding(arguments),
    };

    private string VideoPathFrom(ParseResult arguments) =>
        (arguments.GetValue(_video) ?? arguments.GetRequiredValue(_file)).FullName;

    private FrameRate? FrameRateFrom(ParseResult arguments) =>
        arguments.GetValue(_framesPerSecond) is { } framesPerSecond ? FrameRate.FromFramesPerSecond(framesPerSecond) : null;

    private bool UsesHardwareDecoding(ParseResult arguments) =>
        !NoAcceleration.Equals(arguments.GetValue(_hardwareAcceleration), StringComparison.OrdinalIgnoreCase);
}
