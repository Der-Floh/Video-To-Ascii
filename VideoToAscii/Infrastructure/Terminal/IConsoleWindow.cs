namespace VideoToAscii.Infrastructure.Terminal;

internal interface IConsoleWindow
{
    bool ClosesWithProgram { get; }

    void WaitForKey();
}
