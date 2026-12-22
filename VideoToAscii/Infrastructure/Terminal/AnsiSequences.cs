namespace VideoToAscii.Infrastructure.Terminal;

internal static class AnsiSequences
{
    public static ReadOnlySpan<byte> EnterFullScreen => "\e[?1049h\e[?25l\e[?7l\e[2J"u8;

    public static ReadOnlySpan<byte> LeaveFullScreen => "\e[0m\e[?7h\e[?25h\e[?1049l"u8;

    public static ReadOnlySpan<byte> ClearScreen => "\e[0m\e[2J"u8;

    public static ReadOnlySpan<byte> ClearRestOfLine => "\e[K"u8;

    public static ReadOnlySpan<byte> BeginSynchronizedUpdate => "\e[?2026h"u8;

    public static ReadOnlySpan<byte> EndSynchronizedUpdate => "\e[?2026l"u8;
}
