using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

using VideoToAscii.Models;
using VideoToAscii.Playback;

namespace VideoToAscii.Infrastructure.Input;

internal sealed class KeyboardInput : IPlayerInput
{
    private const int VolumeStep = 5;

    private static readonly TimeSpan SeekStep = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<PlayerCommand> _commands = new();

    public void StartListening()
    {
        if (!Console.IsInputRedirected)
            new Thread(Listen) { IsBackground = true, Name = "Keyboard" }.Start();
    }

    public bool TryRead([NotNullWhen(true)] out PlayerCommand? command) => _commands.TryDequeue(out command);

    public static PlayerCommand? ToCommand(ConsoleKey key) => key switch
    {
        ConsoleKey.Spacebar => new TogglePause(),
        ConsoleKey.LeftArrow => new SeekBy(-SeekStep),
        ConsoleKey.RightArrow => new SeekBy(SeekStep),
        ConsoleKey.UpArrow => new ChangeVolumeBy(VolumeStep),
        ConsoleKey.DownArrow => new ChangeVolumeBy(-VolumeStep),
        ConsoleKey.M => new ToggleMute(),
        ConsoleKey.Q or ConsoleKey.Escape => new Quit(),
        _ => null,
    };

    private void Listen()
    {
        try
        {
            while (true)
            {
                if (ToCommand(Console.ReadKey(intercept: true).Key) is { } command)
                    _commands.Enqueue(command);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
        }
    }
}
