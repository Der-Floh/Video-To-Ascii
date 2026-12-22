using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Terminal;

internal interface ITerminal
{
    CellSize Size { get; }

    bool IsInteractive { get; }

    IDisposable EnterFullScreen();

    void Write(ReadOnlySpan<byte> utf8Text);
}
