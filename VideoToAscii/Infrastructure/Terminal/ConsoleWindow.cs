using System.Runtime.InteropServices;

namespace VideoToAscii.Infrastructure.Terminal;

internal sealed partial class ConsoleWindow : IConsoleWindow
{
    public bool ClosesWithProgram =>
        OperatingSystem.IsWindows()
        && !Console.IsInputRedirected
        && !Console.IsOutputRedirected
        && CountProgramsInConsole() == 1;

    public void WaitForKey()
    {
        Console.WriteLine();
        Console.Write("Press any key to close this window.");
        Console.ReadKey(intercept: true);
    }

    private static uint CountProgramsInConsole()
    {
        var firstProcessId = 0u;
        return GetConsoleProcessList(ref firstProcessId, capacity: 1);
    }

    [LibraryImport("kernel32")]
    private static partial uint GetConsoleProcessList(ref uint processIds, uint capacity);
}
