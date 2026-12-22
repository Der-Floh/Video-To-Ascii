using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace VideoToAscii.Localization;

internal sealed partial class SystemLanguage : ISystemLanguage
{
    private const int LocaleNameMaxLength = 85;

    public string? Code => (OperatingSystem.IsWindows() ? GetWindowsLocale() : GetUnixLocale())?.Split('-', '_', '.', '@')[0];

    private static string? GetUnixLocale() =>
        new[] { "LC_ALL", "LC_MESSAGES", "LANG" }
            .Select(Environment.GetEnvironmentVariable)
            .FirstOrDefault(locale => !string.IsNullOrEmpty(locale));

    [SupportedOSPlatform("windows")]
    private static string? GetWindowsLocale()
    {
        Span<char> name = stackalloc char[LocaleNameMaxLength];
        var lengthWithTerminator = GetUserDefaultLocaleName(ref MemoryMarshal.GetReference(name), name.Length);
        return lengthWithTerminator > 1 ? name[..(lengthWithTerminator - 1)].ToString() : null;
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetUserDefaultLocaleName(ref char localeName, int bufferLength);
}
