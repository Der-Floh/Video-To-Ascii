using Microsoft.Extensions.DependencyInjection;

using VideoToAscii.Cli;

namespace VideoToAscii.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void Registers_everything_the_command_needs()
    {
        using var services = new ServiceCollection()
            .AddVideoToAscii()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(services.GetRequiredService<VideoToAsciiCommand>());
    }
}
