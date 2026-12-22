using Microsoft.Extensions.Time.Testing;

using VideoToAscii.Infrastructure.Terminal;
using VideoToAscii.Models;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeTerminal(FakeTimeProvider? time = null) : ITerminal
{
    public CellSize Size { get; set; } = new(20, 10);

    public bool IsInteractive { get; set; } = true;

    public TimeSpan WriteDuration { get; set; }

    public int WriteCount { get; private set; }

    public bool IsFullScreen { get; private set; }

    public IDisposable EnterFullScreen()
    {
        IsFullScreen = true;
        return new Scope(() => IsFullScreen = false);
    }

    public void Write(ReadOnlySpan<byte> utf8Text)
    {
        WriteCount++;
        time?.Advance(WriteDuration);
    }

    private sealed class Scope(Action leave) : IDisposable
    {
        public void Dispose() => leave();
    }
}
