using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;
using VideoToAscii.Playback;

namespace VideoToAscii.Tests.Support;

internal sealed class FakePlayerInput : IPlayerInput
{
    private readonly Queue<PlayerCommand> _commands = [];

    public void Press(params ReadOnlySpan<PlayerCommand> commands)
    {
        foreach (var command in commands)
            _commands.Enqueue(command);
    }

    public void StartListening()
    {
    }

    public bool TryRead([NotNullWhen(true)] out PlayerCommand? command) => _commands.TryDequeue(out command);
}
