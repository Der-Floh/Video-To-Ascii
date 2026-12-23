using System.Runtime.Versioning;

using Microsoft.Win32;

using VideoToAscii.Infrastructure.Installation;

namespace VideoToAscii.Tests.Infrastructure;

[SupportedOSPlatform("windows")]
public sealed class RegistryUserPathStoreTests : IDisposable
{
    private const string ValueName = "Path";

    private readonly string _keyName = $@"Software\VideoToAscii.Tests-{Guid.NewGuid():N}";

    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
            Registry.CurrentUser.DeleteSubKeyTree(_keyName, throwOnMissingSubKey: false);
    }

    [Theory]
    [InlineData(RegistryValueKind.ExpandString)]
    [InlineData(RegistryValueKind.String)]
    public void Keeps_references_to_other_variables_and_the_kind_of_the_value(RegistryValueKind kind)
    {
        var store = CreateStore();
        SetPath(@"%USERPROFILE%\bin", kind);

        store.Write(store.Read() + @";C:\Tools");

        Assert.Equal((kind, @"%USERPROFILE%\bin;C:\Tools"), StoredPath());
    }

    [Fact]
    public void Creates_a_missing_path_and_removes_an_empty_one()
    {
        var store = CreateStore();
        Assert.Equal("", store.Read());

        store.Write(@"%USERPROFILE%\bin");
        Assert.Equal((RegistryValueKind.ExpandString, @"%USERPROFILE%\bin"), StoredPath());

        store.Write("");
        using var key = Registry.CurrentUser.OpenSubKey(_keyName);
        Assert.Null(key?.GetValue(ValueName));
    }

    private RegistryUserPathStore CreateStore()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs the Windows registry.");
        return new RegistryUserPathStore(_keyName);
    }

    private void SetPath(string value, RegistryValueKind kind)
    {
        using var key = Registry.CurrentUser.CreateSubKey(_keyName);
        key.SetValue(ValueName, value, kind);
    }

    private (RegistryValueKind Kind, object? Value) StoredPath()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyName);
        Assert.NotNull(key);
        return (key.GetValueKind(ValueName), key.GetValue(ValueName, defaultValue: null, RegistryValueOptions.DoNotExpandEnvironmentNames));
    }
}
