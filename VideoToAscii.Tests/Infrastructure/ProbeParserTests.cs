using VideoToAscii.Infrastructure.FFmpeg;
using VideoToAscii.Models;

namespace VideoToAscii.Tests.Infrastructure;

public sealed class ProbeParserTests
{
    [Fact]
    public void Reads_streams_and_timing()
    {
        var media = ProbeParser.Parse("movie.mkv", """
            {
              "streams": [
                { "index": 0, "codec_type": "video", "start_time": "0.000000", "width": 1920, "height": 1080, "avg_frame_rate": "30000/1001", "disposition": { "default": 1 } },
                { "index": 1, "codec_type": "audio", "disposition": { "default": 0 }, "tags": { "language": "eng" } },
                { "index": 2, "codec_type": "subtitle" },
                { "index": 3, "codec_type": "audio", "disposition": { "default": 1 }, "tags": { "language": "ger" } }
              ],
              "format": { "start_time": "-0.021000", "duration": "12.500000" }
            }
            """);

        Assert.Equal(TimeSpan.FromMilliseconds(-21), media.StartTime);
        Assert.Equal(TimeSpan.FromSeconds(12.5), media.Duration);
        Assert.Equal(new VideoStreamInfo(0, TimeSpan.Zero, 1920 / 1080.0, new FrameRate(30000, 1001)), media.Video);
        Assert.Equal([new AudioStreamInfo(1, "eng", false), new AudioStreamInfo(3, "ger", true)], media.AudioStreams);
    }

    [Theory]
    [InlineData("0.000000", "0.000000", 0)]
    [InlineData("-0.021000", "0.000000", -40)]
    [InlineData("0.000000", "0.500000", -20)]
    [InlineData("1.400000", "1.410000", 1370)]
    public void Time_zero_lies_on_the_frame_grid_of_the_video(string containerStart, string videoStart, int expectedMilliseconds)
    {
        var media = ProbeParser.Parse("clip.mp4", $$"""
            { "streams": [ { "index": 0, "codec_type": "video", "start_time": "{{videoStart}}", "width": 4, "height": 3, "avg_frame_rate": "25/1" } ],
              "format": { "start_time": "{{containerStart}}" } }
            """);

        Assert.Equal(expectedMilliseconds, media.TimeZero.TotalMilliseconds, precision: 3);
    }

    [Fact]
    public void Skips_cover_art()
    {
        var media = ProbeParser.Parse("song.mkv", """
            { "streams": [
              { "index": 0, "codec_type": "video", "width": 600, "height": 600, "disposition": { "attached_pic": 1 } },
              { "index": 1, "codec_type": "video", "width": 640, "height": 480, "avg_frame_rate": "25/1" } ] }
            """);

        Assert.Equal(1, media.Video.Index);
    }

    [Theory]
    [InlineData("1:1", 0, 720 / 576.0)]
    [InlineData("64:45", 0, 16 / 9.0)]
    [InlineData("0:1", 0, 720 / 576.0)]
    [InlineData("1:1", -90, 576 / 720.0)]
    [InlineData("1:1", 270, 576 / 720.0)]
    [InlineData("1:1", 180, 720 / 576.0)]
    public void Applies_pixel_shape_and_rotation(string sampleAspectRatio, int rotation, double expected)
    {
        var media = ProbeParser.Parse("clip.mp4", $$"""
            { "streams": [ { "index": 0, "codec_type": "video", "width": 720, "height": 576, "avg_frame_rate": "25/1",
              "sample_aspect_ratio": "{{sampleAspectRatio}}", "side_data_list": [ { "rotation": {{rotation}} } ] } ] }
            """);

        Assert.Equal(expected, media.Video.AspectRatio, precision: 6);
    }

    [Fact]
    public void Falls_back_when_frame_rate_and_duration_are_unknown()
    {
        var media = ProbeParser.Parse("stream.ts", """
            { "streams": [ { "index": 0, "codec_type": "video", "width": 4, "height": 3, "avg_frame_rate": "0/0", "r_frame_rate": "0/0" } ], "format": {} }
            """);

        Assert.Equal(FrameRate.Default, media.Video.FrameRate);
        Assert.Equal(TimeSpan.Zero, media.StartTime);
        Assert.Null(media.Duration);
    }

    [Fact]
    public void Explains_unreadable_probe_output()
    {
        var exception = Assert.Throws<VideoToAsciiException>(() => ProbeParser.Parse("clip.mp4", """{ "streams": [ """));

        Assert.Equal("Could not understand what ffprobe reported about \"clip.mp4\".", exception.Message);
    }

    [Fact]
    public void Rejects_files_without_video()
    {
        var exception = Assert.Throws<VideoToAsciiException>(() =>
            ProbeParser.Parse("/music/song.mp3", """{ "streams": [ { "index": 0, "codec_type": "audio" } ] }"""));

        Assert.Equal("\"song.mp3\" contains no video.", exception.Message);
    }
}
