using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Infrastructure;

public sealed class FFmpegLocatorTests : IDisposable
{
    private readonly TemporaryDirectory _first = new();
    private readonly TemporaryDirectory _second = new();

    public void Dispose()
    {
        _first.Dispose();
        _second.Dispose();
    }

    [Fact]
    public void Prefers_earlier_directories()
    {
        var fileName = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
        var expected = _first.CreateFile(fileName);
        _second.CreateFile(fileName);

        Assert.Equal(expected, new FFmpegLocator([_first.Path, _second.Path]).Find("ffmpeg"));
    }

    [Fact]
    public void Explains_how_to_install_a_missing_ffmpeg()
    {
        var exception = Assert.Throws<VideoToAsciiException>(() => new FFmpegLocator([_first.Path]).Find("ffmpeg"));

        Assert.Contains("Install FFmpeg", exception.Message);
    }
}
