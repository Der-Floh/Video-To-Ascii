using VideoToAscii.Infrastructure.Installation;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Infrastructure;

public sealed class SetupHooksTests
{
    private readonly FakeUserPathStore _store = new() { Value = @"C:\Tools" };

    [Fact]
    public void Installing_adds_the_program_to_the_path_and_uninstalling_removes_it()
    {
        var hooks = CreateHooks();

        Assert.True(hooks.TryHandle(["--veloapp-install", "2.0.0"]));
        Assert.Equal(@"C:\Tools;C:\App\current", _store.Value);

        Assert.True(hooks.TryHandle(["--veloapp-uninstall", "2.0.0"]));
        Assert.Equal(@"C:\Tools", _store.Value);
    }

    [Theory]
    [InlineData("--veloapp-updated")]
    [InlineData("--veloapp-obsolete")]
    public void Updating_changes_nothing(string hook)
    {
        Assert.True(CreateHooks().TryHandle([hook, "2.1.0"]));

        Assert.Equal(0, _store.WriteCount);
    }

    [Theory]
    [InlineData]
    [InlineData("video.mp4")]
    [InlineData("video.mp4", "--stats")]
    public void Leaves_every_other_start_to_the_command_line(params string[] args)
    {
        Assert.False(CreateHooks().TryHandle(args));

        Assert.Equal(0, _store.WriteCount);
    }

    [Fact]
    public void Closes_at_once_if_the_setup_starts_the_program() =>
        Assert.True(CreateHooks(isFirstStart: true).TryHandle([]));

    private SetupHooks CreateHooks(bool isFirstStart = false) =>
        new(new UserPathRegistration(_store, @"C:\App\current"), isFirstStart);
}
