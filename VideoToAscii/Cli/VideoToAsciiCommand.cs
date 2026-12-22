using System.CommandLine;

using VideoToAscii.Models;
using VideoToAscii.Services;

namespace VideoToAscii.Cli;

internal sealed class VideoToAsciiCommand
{
    private const string DefaultStrategy = "filled-ascii";

    private readonly IPlaybackService _playback;
    private readonly IExportService _export;
    private readonly RootCommand _root;

    private readonly Option<FileInfo> _file = new("--file", "-f")
    {
        Description = "Input video file",
        HelpName = "path",
        Required = true,
    };

    private readonly Option<string> _strategy = new("--strategy", "-s", "--strat")
    {
        Description = "Choose a strategy to render the output",
        DefaultValueFactory = _ => DefaultStrategy,
    };

    private readonly Option<FileInfo?> _output = new("--output", "-o", "--out")
    {
        Description = "Output file to export",
        HelpName = "path",
    };

    private readonly Option<bool> _withAudio = new("--with-audio", "-a", "--audio")
    {
        Description = "Play audio track",
    };

    public VideoToAsciiCommand(IPlaybackService playback, IExportService export)
    {
        _playback = playback;
        _export = export;

        _file.AcceptExistingOnly();
        _strategy.AcceptOnlyFromAmong(StringComparer.OrdinalIgnoreCase, DefaultStrategy, "ascii-color", "just-ascii");
        _output.AcceptLegalFilePathsOnly();

        _root = new RootCommand("Plays videos in the terminal, using colored characters as pixels")
        {
            _file,
            _strategy,
            _output,
            _withAudio,
        };
        _root.SetAction(ExecuteAsync);
    }

    public Task<int> InvokeAsync(string[] args, InvocationConfiguration? configuration = null) =>
        _root.Parse(args is [] ? ["--help"] : args).InvokeAsync(configuration);

    private async Task<int> ExecuteAsync(ParseResult arguments, CancellationToken cancellationToken)
    {
        try
        {
            if (arguments.GetValue(_output) is { } output)
                await _export.ExportAsync(ToExportOptions(arguments, output), cancellationToken);
            else
                await _playback.PlayAsync(ToPlaybackOptions(arguments), cancellationToken);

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

    private PlaybackOptions ToPlaybackOptions(ParseResult arguments) => new()
    {
        FilePath = arguments.GetRequiredValue(_file).FullName,
        Strategy = arguments.GetRequiredValue(_strategy),
        WithAudio = arguments.GetValue(_withAudio),
    };

    private ExportOptions ToExportOptions(ParseResult arguments, FileInfo output) => new()
    {
        FilePath = arguments.GetRequiredValue(_file).FullName,
        OutputPath = output.FullName,
        Strategy = arguments.GetRequiredValue(_strategy),
    };
}
