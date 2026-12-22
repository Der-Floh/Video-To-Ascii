using System.CommandLine;

using VideoToAscii.Infrastructure.Terminal;

namespace VideoToAscii.Cli;

internal sealed class Application(VideoToAsciiCommand command, IConsoleWindow window)
{
    public async Task<int> RunAsync(string[] args, InvocationConfiguration? configuration = null)
    {
        var wasOpenedFromDesktop = args.Length <= 1 && window.ClosesWithProgram;
        var exitCode = await command.InvokeAsync(args, configuration);

        var hasTextToRead = args is [] || exitCode == ExitCodes.Failure;
        if (wasOpenedFromDesktop && hasTextToRead)
            window.WaitForKey();

        return exitCode;
    }
}
