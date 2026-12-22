using System.Runtime.Versioning;

using Velopack;

namespace VideoToAscii.Infrastructure.Installation;

[SupportedOSPlatform("windows")]
internal static class SetupHooks
{
    public static bool WasStartedBySetup()
    {
        var userPath = new UserPathRegistration(new RegistryUserPathStore(), AppContext.BaseDirectory);
        var isFirstStartAfterSetup = false;

        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => userPath.Register())
            .OnBeforeUninstallFastCallback(_ => userPath.Unregister())
            .OnFirstRun(_ => isFirstStartAfterSetup = true)
            .Run();

        return isFirstStartAfterSetup;
    }
}
