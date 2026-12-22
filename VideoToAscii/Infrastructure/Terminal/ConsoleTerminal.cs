using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Terminal;

internal sealed class ConsoleTerminal : ITerminal
{
    private static readonly CellSize FallbackSize = new(120, 30);

    private readonly Stream _output = Console.OpenStandardOutput();

    public CellSize Size
    {
        get
        {
            try
            {
                var size = new CellSize(Console.WindowWidth, Console.WindowHeight);
                return size.CellCount > 0 ? size : FallbackSize;
            }
            catch (IOException)
            {
                return FallbackSize;
            }
        }
    }

    public bool IsInteractive => !Console.IsOutputRedirected;

    public IDisposable EnterFullScreen() => new FullScreen(this);

    public void Write(ReadOnlySpan<byte> utf8Text)
    {
        _output.Write(utf8Text);
        _output.Flush();
    }

    private sealed class FullScreen : IDisposable
    {
        private readonly ConsoleTerminal _terminal;
        private readonly WindowsConsoleMode? _windowsMode;

        public FullScreen(ConsoleTerminal terminal)
        {
            _terminal = terminal;
            _windowsMode = OperatingSystem.IsWindows() ? new WindowsConsoleMode() : null;
            _terminal.Write(AnsiSequences.EnterFullScreen);
        }

        public void Dispose()
        {
            _terminal.Write(AnsiSequences.LeaveFullScreen);

            if (OperatingSystem.IsWindows())
                _windowsMode?.Dispose();
        }
    }
}
