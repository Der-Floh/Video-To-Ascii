using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace VideoToAscii.Infrastructure.Terminal;

[SupportedOSPlatform("windows")]
internal sealed partial class WindowsConsoleMode : IDisposable
{
    private const int StandardInput = -10;
    private const int StandardOutput = -11;
    private const uint EnableProcessedOutput = 0x0001;
    private const uint EnableVirtualTerminalProcessing = 0x0004;
    private const uint DisableNewlineAutoReturn = 0x0008;
    private const uint EnableMouseSelection = 0x0040;
    private const uint EnableExtendedFlags = 0x0080;

    private readonly Encoding _originalEncoding = Console.OutputEncoding;
    private readonly nint _input = GetStdHandle(StandardInput);
    private readonly nint _output = GetStdHandle(StandardOutput);
    private readonly uint? _originalInputMode;
    private readonly uint? _originalOutputMode;

    public WindowsConsoleMode()
    {
        Console.OutputEncoding = Encoding.UTF8;

        _originalOutputMode = ChangeMode(
            _output, mode => mode | EnableProcessedOutput | EnableVirtualTerminalProcessing | DisableNewlineAutoReturn);

        // A click into the classic console starts a selection, and that blocks all output until a key is pressed.
        _originalInputMode = ChangeMode(_input, mode => (mode | EnableExtendedFlags) & ~EnableMouseSelection);
    }

    public void Dispose()
    {
        if (_originalInputMode is { } inputMode)
            SetConsoleMode(_input, inputMode | EnableExtendedFlags);

        if (_originalOutputMode is { } outputMode)
            SetConsoleMode(_output, outputMode);

        Console.OutputEncoding = _originalEncoding;
    }

    private static uint? ChangeMode(nint consoleHandle, Func<uint, uint> change)
    {
        if (!GetConsoleMode(consoleHandle, out var mode))
            return null;

        SetConsoleMode(consoleHandle, change(mode));
        return mode;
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
