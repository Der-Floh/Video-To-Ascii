using Microsoft.Extensions.DependencyInjection;

using VideoToAscii;
using VideoToAscii.Cli;
using VideoToAscii.Infrastructure.Installation;

if (OperatingSystem.IsWindows() && SetupHooks.ForCurrentProgram().TryHandle(args))
    return ExitCodes.Success;

await using var services = new ServiceCollection().AddVideoToAscii().BuildServiceProvider();
return await services.GetRequiredService<Application>().RunAsync(args);
