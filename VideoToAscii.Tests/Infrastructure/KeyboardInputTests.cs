using VideoToAscii.Infrastructure.Input;
using VideoToAscii.Models;

namespace VideoToAscii.Tests.Infrastructure;

public sealed class KeyboardInputTests
{
    [Fact]
    public void Maps_keys_to_commands()
    {
        Assert.Equal(new TogglePause(), KeyboardInput.ToCommand(ConsoleKey.Spacebar));
        Assert.Equal(new SeekBy(TimeSpan.FromSeconds(-5)), KeyboardInput.ToCommand(ConsoleKey.LeftArrow));
        Assert.Equal(new SeekBy(TimeSpan.FromSeconds(5)), KeyboardInput.ToCommand(ConsoleKey.RightArrow));
        Assert.Equal(new ChangeVolumeBy(5), KeyboardInput.ToCommand(ConsoleKey.UpArrow));
        Assert.Equal(new ChangeVolumeBy(-5), KeyboardInput.ToCommand(ConsoleKey.DownArrow));
        Assert.Equal(new ToggleMute(), KeyboardInput.ToCommand(ConsoleKey.M));
        Assert.Equal(new Quit(), KeyboardInput.ToCommand(ConsoleKey.Q));
        Assert.Equal(new Quit(), KeyboardInput.ToCommand(ConsoleKey.Escape));
        Assert.Null(KeyboardInput.ToCommand(ConsoleKey.X));
    }
}
