using System.Runtime.InteropServices;

using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Models;
using VideoToAscii.Repositories;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Repositories;

public sealed class FFmpegMediaRepositoryTests(FlashAndBeepClips clips) : IClassFixture<FlashAndBeepClips>
{
    private static readonly PixelSize FrameSize = new(8, 4);
    private static readonly FrameRate FrameRate = new(30, 1);

    private readonly FFmpegMediaRepository _repository = new(FFmpegLocator.ForCurrentEnvironment());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("aligned.mkv", 0, 0)]
    [InlineData("aligned.mkv", 2.3, 0)]
    [InlineData("late-audio.mkv", 0, 0)]
    [InlineData("late-audio.mkv", 2.3, 0)]
    [InlineData("picture-10ms-late.mkv", 0, 10)]
    [InlineData("picture-10ms-late.mkv", 2.3, 10)]
    [InlineData("shifted-start.ts", 0, 0)]
    public async Task Flashes_and_beeps_keep_their_original_distance(string clip, double startSeconds, int pictureDelayInMilliseconds)
    {
        var start = FrameRate.StartOfFrameAt(TimeSpan.FromSeconds(startSeconds));
        var media = await _repository.GetInfoAsync(clips.PathOf(clip), CancellationToken);

        var flashes = FindFlashes(media, start);
        var beeps = FindBeeps(media, start);

        var firstEvent = Math.Floor(startSeconds) + 1 - startSeconds;
        Assert.Equal(firstEvent, flashes[0].TotalSeconds, tolerance: 0.05);
        Assert.Equal(flashes.Count, beeps.Count);
        Assert.All(flashes.Zip(beeps), pair =>
            Assert.Equal(pictureDelayInMilliseconds, (pair.First - pair.Second).TotalMilliseconds, tolerance: 2));
    }

    [Theory]
    [InlineData(0, 30, 180)]
    [InlineData(0, 10, 60)]
    [InlineData(4, 10, 20)]
    [InlineData(4, 60, 120)]
    [InlineData(5.5, 25, 13)]
    public async Task Delivers_exactly_the_frames_of_the_remaining_time(double startSeconds, int framesPerSecond, int expectedFrames)
    {
        var frameRate = new FrameRate(framesPerSecond, 1);
        var start = frameRate.StartOfFrameAt(TimeSpan.FromSeconds(startSeconds));
        var media = await _repository.GetInfoAsync(clips.Aligned, CancellationToken);

        using var stream = _repository.OpenRgbFrames(media, new VideoRequest(FrameSize, frameRate, start, UseHardwareDecoding: false));
        var frame = new byte[FrameSize.ByteCount];
        var frameCount = 0;
        while (stream.ReadUntilFull(frame) == frame.Length)
            frameCount++;

        Assert.InRange(frameCount, expectedFrames - 1, expectedFrames + 1);
    }

    [Fact]
    public async Task Delivers_nothing_after_the_end()
    {
        var media = await _repository.GetInfoAsync(clips.Aligned, CancellationToken);
        var afterTheEnd = TimeSpan.FromSeconds(20);

        using var frames = _repository.OpenRgbFrames(media, new VideoRequest(FrameSize, FrameRate, afterTheEnd, UseHardwareDecoding: true));
        using var samples = _repository.OpenPcmSamples(media, media.AudioStreams[0], afterTheEnd);

        Assert.Equal(0, frames.Read(new byte[16]));
        Assert.Equal(0, samples.Read(new byte[16]));
    }

    [Fact]
    public async Task Reads_information_about_a_file()
    {
        var media = await _repository.GetInfoAsync(clips.Aligned, CancellationToken);

        Assert.Equal(64 / 36.0, media.Video.AspectRatio, precision: 3);
        Assert.Equal(30, media.Video.FrameRate.FramesPerSecond);
        Assert.Equal(6, media.Duration!.Value.TotalSeconds, tolerance: 0.1);
        Assert.Single(media.AudioStreams);
    }

    [Fact]
    public async Task Explains_why_a_broken_file_cannot_be_read()
    {
        var exception = await Assert.ThrowsAsync<VideoToAsciiException>(() =>
            _repository.GetInfoAsync(clips.Broken, CancellationToken));

        Assert.Equal("Could not read \"broken.mp4\": Invalid data found when processing input", exception.Message);
    }

    [Fact]
    public async Task Reports_when_ffmpeg_cannot_decode()
    {
        var media = await _repository.GetInfoAsync(clips.Aligned, CancellationToken);
        var missingStream = media with { Video = media.Video with { Index = 9 } };

        using var frames = _repository.OpenRgbFrames(missingStream, new VideoRequest(FrameSize, FrameRate, TimeSpan.Zero, false));

        Assert.Throws<VideoToAsciiException>(() => frames.Read(new byte[16]));
    }

    [Fact]
    public async Task Disposing_ends_a_read_that_waits_for_the_first_frame()
    {
        var media = await _repository.GetInfoAsync(clips.Aligned, CancellationToken);

        await Task.WhenAll(Enumerable.Range(0, 12).Select(async delay =>
        {
            var frames = _repository.OpenRgbFrames(media, new VideoRequest(FrameSize, FrameRate, TimeSpan.Zero, false));
            var reader = Task.Factory.StartNew(() => ReadToEnd(frames), CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            await Task.Delay(delay, CancellationToken);
            frames.Dispose();

            await reader.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken);
        }));
    }

    [Fact]
    public async Task Disposing_really_ends_ffmpeg()
    {
        using var directory = new TemporaryDirectory();
        var clip = directory.GetPath("clip.mkv");
        File.Copy(clips.Aligned, clip);
        var media = await _repository.GetInfoAsync(clip, CancellationToken);

        var frames = _repository.OpenRgbFrames(media, new VideoRequest(new PixelSize(1920, 1080), FrameRate, TimeSpan.Zero, false));
        frames.Read(new byte[1000]);
        frames.Dispose();

        Assert.True(SpinWait.SpinUntil(() => CanDelete(clip), TimeSpan.FromSeconds(5)), "ffmpeg still has the file open");
    }

    private static bool CanDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void ReadToEnd(IMediaStream stream)
    {
        var buffer = new byte[1 << 16];
        while (stream.Read(buffer) > 0)
        {
        }
    }

    private List<TimeSpan> FindFlashes(MediaInfo media, TimeSpan start)
    {
        using var stream = _repository.OpenRgbFrames(media, new VideoRequest(FrameSize, FrameRate, start, UseHardwareDecoding: false));
        var frame = new byte[FrameSize.ByteCount];
        var flashes = new List<TimeSpan>();
        var wasBright = false;

        for (var index = 0; stream.ReadUntilFull(frame) == frame.Length; index++)
        {
            var isBright = frame[0] > 128;
            if (isBright && !wasBright)
                flashes.Add(FrameRate.TimeOf(index));

            wasBright = isBright;
        }

        return flashes;
    }

    private List<TimeSpan> FindBeeps(MediaInfo media, TimeSpan start)
    {
        const int quietSamplesBetweenBeeps = AudioFormat.SampleRate / 3;

        using var stream = _repository.OpenPcmSamples(media, media.AudioStreams[0], start);
        var chunk = new byte[AudioFormat.BytesPerFrame * 480];
        var beeps = new List<TimeSpan>();
        var lastLoudPosition = -quietSamplesBetweenBeeps;

        for (var position = 0; stream.ReadUntilFull(chunk) is > 0 and var count;)
        {
            foreach (var frame in MemoryMarshal.Cast<byte, (short Left, short Right)>(chunk.AsSpan(0, count)))
            {
                if (Math.Abs((int)frame.Left) > 6000)
                {
                    if (position - lastLoudPosition > quietSamplesBetweenBeeps)
                        beeps.Add(TimeSpan.FromSeconds((double)position / AudioFormat.SampleRate));

                    lastLoudPosition = position;
                }

                position++;
            }
        }

        return beeps;
    }
}
