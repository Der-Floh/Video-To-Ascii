using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace VideoToAscii.Infrastructure.Terminal;

[SupportedOSPlatform("windows")]
internal sealed partial class WindowsConsoleMode : IDisposable
{
    private const int StandardOutput = -11;
    private const uint EnableProcessedOutput = 0x0001;
    private const uint EnableVirtualTerminalProcessing = 0x0004;
    private const uint DisableNewlineAutoReturn = 0x0008;

    private readonly Encoding _originalEncoding = Console.OutputEncoding;
    private readonly nint _output = GetStdHandle(StandardOutput);
    private readonly uint? _originalMode;

    public WindowsConsoleMode()
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (!GetConsoleMode(_output, out var mode))
            return;

        _originalMode = mode;
        SetConsoleMode(_output, mode | EnableProcessedOutput | EnableVirtualTerminalProcessing | DisableNewlineAutoReturn);
    }

    public void Dispose()
    {
        if (_originalMode is { } mode)
            SetConsoleMode(_output, mode);

        Console.OutputEncoding = _originalEncoding;
    }

    [LibraryImport("kernel32")]
    private static partial nint GetStdHandle(int standardHandle);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetConsoleMode(nint consoleHandle, out uint mode);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleMode(nint consoleHandle, uint mode);
}
