using System.Runtime.Versioning;

namespace VideoToAscii.Infrastructure.Installation;

internal sealed class SetupHooks(UserPathRegistration userPath, bool isFirstStart)
{
    [SupportedOSPlatform("windows")]
    public static SetupHooks ForCurrentProgram() => new(
        new UserPathRegistration(new RegistryUserPathStore(), AppContext.BaseDirectory),
        isFirstStart: Environment.GetEnvironmentVariable("VELOPACK_FIRSTRUN") is not null);

    public bool TryHandle(string[] args)
    {
        switch (args)
        {
            case ["--veloapp-install", _]:
                userPath.Register();
                return true;

            case ["--veloapp-uninstall", _]:
                userPath.Unregister();
                return true;

            case ["--veloapp-updated" or "--veloapp-obsolete", _]:
                return true;

            default:
                return isFirstStart;
        }
    }
}
