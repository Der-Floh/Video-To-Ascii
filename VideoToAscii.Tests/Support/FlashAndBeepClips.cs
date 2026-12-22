using System.Diagnostics;

using VideoToAscii.Infrastructure.FFmpeg;

namespace VideoToAscii.Tests.Support;

public sealed class FlashAndBeepClips : IAsyncLifetime
{
    private const string Flashes = "color=black:s=64x36:r=30:d=6,drawbox=c=white:t=fill:enable='gte(t,0.5)*lt(mod(t,1),0.1)'";
    private const string Beeps = "aevalsrc='0.8*sin(2*PI*1000*t)*gte(t,0.5)*lt(mod(t,1),0.1)':s=48000:d=6";

    private readonly TemporaryDirectory _directory = new();

    public string Aligned => _directory.GetPath("aligned.mkv");
    public string LateAudio => _directory.GetPath("late-audio.mkv");
    public string ShiftedStart => _directory.GetPath("shifted-start.ts");
    public string PictureTenMillisecondsLate => _directory.GetPath("picture-10ms-late.mkv");
    public string Colorful => _directory.GetPath("colorful.mkv");
    public string Silent => _directory.GetPath("silent.mkv");
    public string Broken => _directory.GetPath("broken.mp4");

    public string PathOf(string name) => _directory.GetPath(name);

    public async ValueTask InitializeAsync()
    {
        string[] lossless = ["-c:v", "ffv1", "-c:a", "pcm_s16le"];
        await File.WriteAllTextAsync(Broken, "this is not a video");
        await Task.WhenAll(
            CreateAsync(Aligned, ["-f", "lavfi", "-i", Flashes, "-f", "lavfi", "-i", Beeps, .. lossless]),
            CreateAsync(LateAudio, ["-f", "lavfi", "-i", Flashes, "-itsoffset", "0.7", "-f", "lavfi", "-i", $"{Beeps},atrim=start=0.7,asetpts=PTS-STARTPTS", .. lossless]),
            CreateAsync(ShiftedStart, ["-f", "lavfi", "-i", Flashes, "-f", "lavfi", "-i", Beeps, "-c:v", "mpeg2video", "-q:v", "2", "-c:a", "mp2", "-output_ts_offset", "5"]),
            CreateAsync(Colorful, ["-f", "lavfi", "-i", "testsrc2=s=64x36:r=30:d=1", "-c:v", "ffv1"]),
            CreateAsync(Silent, ["-f", "lavfi", "-i", Flashes, "-c:v", "ffv1"]));

        await CreateAsync(
            PictureTenMillisecondsLate,
            ["-itsoffset", "0.01", "-i", Silent, "-i", Aligned, "-map", "0:v", "-map", "1:a", "-c", "copy"]);
    }

    public ValueTask DisposeAsync()
    {
        _directory.Dispose();
        return ValueTask.CompletedTask;
    }

    private static async Task CreateAsync(string path, IEnumerable<string> arguments)
    {
        var ffmpeg = FFmpegLocator.ForCurrentEnvironment().Find("ffmpeg");
        var result = await Process.RunAndCaptureTextAsync(ffmpeg, ["-v", "error", "-nostdin", .. arguments, path]);
        Assert.True(result.ExitStatus.ExitCode == 0, result.StandardError);
    }
}
