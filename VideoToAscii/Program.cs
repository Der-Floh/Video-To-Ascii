using Microsoft.Extensions.DependencyInjection;

using VideoToAscii;
using VideoToAscii.Cli;

await using var services = new ServiceCollection().AddVideoToAscii().BuildServiceProvider();
return await services.GetRequiredService<VideoToAsciiCommand>().InvokeAsync(args);
