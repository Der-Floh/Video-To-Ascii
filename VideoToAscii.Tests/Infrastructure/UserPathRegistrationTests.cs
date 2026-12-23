using VideoToAscii.Infrastructure.Installation;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Infrastructure;

public sealed class UserPathRegistrationTests
{
    private const string Folder = @"C:\Users\Test\AppData\Local\videotoascii\current";

    private readonly FakeUserPathStore _store = new();
    private readonly UserPathRegistration _registration;

    public UserPathRegistrationTests() => _registration = new UserPathRegistration(_store, Folder + Path.DirectorySeparatorChar);

    [Theory]
    [InlineData("", Folder)]
    [InlineData(@"C:\Tools", @"C:\Tools;" + Folder)]
    [InlineData(@"C:\Tools;", @"C:\Tools;" + Folder + ";")]
    [InlineData(@"%USERPROFILE%\bin;;C:\Tools", @"%USERPROFILE%\bin;;C:\Tools;" + Folder)]
    public void Adds_the_folder_last_and_removes_it_without_a_trace(string path, string expected)
    {
        _store.Value = path;

        _registration.Register();
        Assert.Equal(expected, _store.Value);

        _registration.Unregister();
        Assert.Equal(path, _store.Value);
    }

    [Theory]
    [InlineData(Folder)]
    [InlineData(@"c:\users\test\appdata\local\VIDEOTOASCII\current\")]
    [InlineData("\"" + Folder + "\"")]
    [InlineData(" " + Folder + " ")]
    [InlineData(@"%VIDEOTOASCII_TESTS_ROOT%\videotoascii\current")]
    public void Recognizes_the_folder_in_every_spelling(string entry)
    {
        Environment.SetEnvironmentVariable("VIDEOTOASCII_TESTS_ROOT", @"C:\Users\Test\AppData\Local");
        _store.Value = $@"C:\Tools;{entry};D:\Bin";

        _registration.Register();
        Assert.Equal(0, _store.WriteCount);

        _registration.Unregister();
        Assert.Equal(@"C:\Tools;D:\Bin", _store.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"C:\Tools;;D:\Bin")]
    [InlineData(@"C:\Users\Test\AppData\Local\videotoascii;C:\Users\Test\AppData\Local\videotoascii\current\bin")]
    public void Leaves_a_path_without_the_folder_alone(string path)
    {
        _store.Value = path;

        _registration.Unregister();

        Assert.Equal(0, _store.WriteCount);
    }
}
