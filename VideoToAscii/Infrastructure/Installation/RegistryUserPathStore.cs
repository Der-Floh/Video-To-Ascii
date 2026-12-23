using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Win32;

namespace VideoToAscii.Infrastructure.Installation;

// Environment.SetEnvironmentVariable would replace references like %USERPROFILE% in the PATH with their current values.
[SupportedOSPlatform("windows")]
internal sealed partial class RegistryUserPathStore(string keyName = "Environment") : IUserPathStore
{
    private const string ValueName = "Path";

    private const nint AllWindows = 0xFFFF;
    private const uint SettingChanged = 0x001A;
    private const uint SkipHungWindows = 0x0002;
    private const uint TimeoutInMilliseconds = 1000;

    public string Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyName);
        return key?.GetValue(ValueName, defaultValue: null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
    }

    public void Write(string path)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(keyName))
        {
            if (path is "")
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            else
                key.SetValue(ValueName, path, KindOf(key));
        }

        TellRunningPrograms();
    }

    private static RegistryValueKind KindOf(RegistryKey key) =>
        key.GetValue(ValueName) is null ? RegistryValueKind.ExpandString : key.GetValueKind(ValueName);

    private static void TellRunningPrograms() =>
        SendMessageTimeout(AllWindows, SettingChanged, 0, "Environment", SkipHungWindows, TimeoutInMilliseconds, out _);

    [LibraryImport("user32", EntryPoint = "SendMessageTimeoutW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint SendMessageTimeout(
        nint window, uint message, nuint wParam, string lParam, uint flags, uint timeout, out nuint result);
}
