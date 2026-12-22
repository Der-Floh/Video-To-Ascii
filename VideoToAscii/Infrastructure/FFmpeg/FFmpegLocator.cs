namespace VideoToAscii.Infrastructure.FFmpeg;

internal sealed class FFmpegLocator(IReadOnlyList<string> searchDirectories)
{
    private static string InstallHint => OperatingSystem.IsWindows()
        ? "winget install Gyan.FFmpeg"
        : "sudo apt install ffmpeg";

    public static FFmpegLocator ForCurrentEnvironment() => new([AppContext.BaseDirectory, .. PathDirectories()]);

    public string Find(string tool)
    {
        var fileName = OperatingSystem.IsWindows() ? $"{tool}.exe" : tool;

        return searchDirectories
            .Select(directory => Path.Combine(directory, fileName))
            .FirstOrDefault(File.Exists)
            ?? throw new VideoToAsciiException(
                $"{tool} was not found. Install FFmpeg, for example with \"{InstallHint}\", or put it next to VideoToAscii.");
    }

    private static IEnumerable<string> PathDirectories() =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator)
            .Select(directory => directory.Trim().Trim('"'))
            .Where(Path.IsPathFullyQualified);
}
