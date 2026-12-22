using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;

using VideoToAscii.Exporting;
using VideoToAscii.Models;
using VideoToAscii.Tests.Support;

namespace VideoToAscii.Tests.Exporting;

public sealed class FrameExporterTests : IDisposable
{
    private const string FirstRow = "\e[38;2;255;0;0m██\e[38;2;0;0;255m░░\e[0m";
    private const string SecondRow = "\e[38;2;0;255;0m▓▓▓▓\e[0m";

    private static readonly CellSize Size = new(4, 2);
    private static readonly FrameFormat Format = new(Size, new FrameRate(10, 1), CellColors.Foreground);

    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Text_contains_the_rows_of_every_frame()
    {
        var text = File.ReadAllText(Export("video.txt", CreateFrame(), CreateFrame()));

        Assert.Equal($"{FirstRow}\n{SecondRow}\n\n{FirstRow}\n{SecondRow}\n\n", text);
    }

    [Fact]
    public void Unknown_extensions_are_written_as_text() =>
        Assert.StartsWith(FirstRow, File.ReadAllText(Export("video.unknown", CreateFrame())));

    [Fact]
    public void Plain_ascii_contains_no_escape_codes()
    {
        var path = _directory.GetPath("plain.txt");
        using (var exporter = new FrameExporterFactory().Create(path, Format with { Colors = CellColors.None }))
            exporter.Write(Frames.Filled(Size, new Cell('@')));

        Assert.Equal("@@@@\n@@@@\n\n", File.ReadAllText(path));
    }

    [Fact]
    public void Json_is_a_list_of_frames_with_all_their_rows()
    {
        var path = Export("video.json", CreateFrame(), CreateFrame(), CreateFrame());

        var frames = JsonSerializer.Deserialize<string[][]>(File.ReadAllBytes(path));

        Assert.NotNull(frames);
        Assert.Equal(3, frames.Length);
        Assert.All(frames, rows => Assert.Equal([FirstRow, SecondRow], rows));
    }

    [Fact]
    public void Cast_replays_the_frames_at_the_right_time()
    {
        var random = new Random(7);
        AsciiFrame[] frames = [.. Enumerable.Range(0, 5).Select(_ => Frames.Random(Size, random))];
        var lines = File.ReadAllLines(Export("video.cast", frames));

        using var header = JsonDocument.Parse(lines[0]);
        Assert.Equal(2, header.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(4, header.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(2, header.RootElement.GetProperty("height").GetInt32());

        var events = lines[1..].Select(line => JsonDocument.Parse(line).RootElement).ToArray();
        Assert.Equal([0, 0, 0.1, 0.2, 0.3, 0.4, 0.5], events.Select(entry => entry[0].GetDouble()));
        Assert.All(events, entry => Assert.Equal("o", entry[1].GetString()));

        var screen = new VirtualScreen(Size);
        foreach (var output in events.Skip(1).Take(frames.Length).Zip(frames))
        {
            screen.Write(Encoding.UTF8.GetBytes(output.First[2].GetString()!));
            Assert.True(screen[3, 1].Foreground.LooksLike(output.Second.Row(1)[3].Foreground, tolerance: 4));
            Assert.Equal(output.Second.Row(1)[3].Glyph, screen[3, 1].Glyph);
        }
    }

    [Fact]
    public async Task Shell_script_plays_in_real_time_and_restores_the_cursor()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Needs bash.");
        var path = Export("video.sh", [.. Enumerable.Repeat(CreateFrame(), 11)]);

        var startedAt = Stopwatch.GetTimestamp();
        var output = await ProcessRunner.RunAsync("bash", path);

        Assert.InRange(Stopwatch.GetElapsedTime(startedAt).TotalSeconds, 1, 5);
        Assert.StartsWith($"\e[?25l\e[2J\e[H{FirstRow}\n{SecondRow}\e[H{FirstRow}", output);
        Assert.EndsWith("\e[0m\e[?25h\n", output);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Shell_scripts_are_executable()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no executable flag.");

        Assert.True(File.GetUnixFileMode(Export("video.sh", CreateFrame())).HasFlag(UnixFileMode.UserExecute));
        Assert.False(File.GetUnixFileMode(Export("video.txt", CreateFrame())).HasFlag(UnixFileMode.UserExecute));
    }

    [Theory]
    [InlineData("video.ps1", "-ExecutionPolicy", "Bypass", "-File")]
    [InlineData("video.bat")]
    public async Task Windows_scripts_play_in_real_time_and_restore_the_cursor(string fileName, params string[] powerShellArguments)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs Windows.");
        var path = Export(fileName, [.. Enumerable.Repeat(CreateFrame(), 21)]);

        var startedAt = Stopwatch.GetTimestamp();
        var output = powerShellArguments is []
            ? await ProcessRunner.RunAsync("cmd", "/c", path)
            : await ProcessRunner.RunAsync("powershell", ["-NoProfile", .. powerShellArguments, path]);

        Assert.True(Stopwatch.GetElapsedTime(startedAt) > TimeSpan.FromSeconds(2));
        Assert.Contains($"\e[?25l\e[2J\e[H{FirstRow}\r\n{SecondRow}\e[H{FirstRow}", output);
        Assert.EndsWith("\e[0m\e[?25h", output.TrimEnd());
    }

    [Theory]
    [InlineData("video.sh", "#!/usr/bin/env bash\n", "\n")]
    [InlineData("video.bat", "@echo off\r\n", "\r\n")]
    [InlineData("video.ps1", "\uFEFF$reader = [IO.StreamReader]", "\r\n")]
    public void Scripts_start_correctly_and_use_the_line_endings_of_their_platform(string fileName, string expectedStart, string newLine)
    {
        var script = Encoding.UTF8.GetString(File.ReadAllBytes(Export(fileName, CreateFrame())));

        Assert.StartsWith(expectedStart, script, StringComparison.Ordinal);
        Assert.Equal(script.ReplaceLineEndings(newLine), script);
    }

    private static AsciiFrame CreateFrame()
    {
        var frame = new AsciiFrame(Size);
        frame.Cells.AsSpan(0, 2).Fill(new Cell('█', new Color(255, 0, 0)));
        frame.Cells.AsSpan(2, 2).Fill(new Cell('░', new Color(0, 0, 255)));
        frame.Cells.AsSpan(4, 4).Fill(new Cell('▓', new Color(0, 255, 0)));
        return frame;
    }

    private string Export(string fileName, params ReadOnlySpan<AsciiFrame> frames)
    {
        var path = _directory.GetPath(fileName);
        using var exporter = new FrameExporterFactory().Create(path, Format);

        foreach (var frame in frames)
            exporter.Write(frame);

        return path;
    }
}
