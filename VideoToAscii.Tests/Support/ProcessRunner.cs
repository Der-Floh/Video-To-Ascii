using System.Diagnostics;
using System.Text;

namespace VideoToAscii.Tests.Support;

internal static class ProcessRunner
{
    public static async Task<string> RunAsync(string fileName, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        var result = await Process.RunAndCaptureTextAsync(startInfo, TestContext.Current.CancellationToken);

        Assert.Equal("", result.StandardError);
        Assert.Equal(0, result.ExitStatus.ExitCode);
        return result.StandardOutput;
    }
}
