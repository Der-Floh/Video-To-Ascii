using System.Globalization;

using VideoToAscii.Models;

namespace VideoToAscii.Exporting;

internal sealed record ScriptTemplate(string Header, string BeforeFrame, string AfterFrame, string Footer, string NewLine, bool HasByteOrderMark)
{
    private const string WindowsNewLine = "\r\n";
    private const string UnixNewLine = "\n";

    public static ScriptTemplate Shell(FrameRate frameRate) => new(
        Header: $$"""
            #!/usr/bin/env bash
            frame_us={{Math.Round(frameRate.FrameDuration.TotalMicroseconds)}}
            shown=0
            started_us=${EPOCHREALTIME//[!0-9]/}

            restore() { printf '\033[0m\033[?25h\n'; }
            trap restore EXIT

            frame() {
              local wait_us=$frame_us pause
              if [[ -n $started_us ]]; then
                wait_us=$((started_us + shown * frame_us - ${EPOCHREALTIME//[!0-9]/}))
              fi
              if ((wait_us > 0)); then
                printf -v pause '%d.%06d' $((wait_us / 1000000)) $((wait_us % 1000000))
                sleep "$pause"
              fi
              printf '\033[H%s' "$1"
              shown=$((shown + 1))
            }

            printf '\033[?25l\033[2J'

            """,
        BeforeFrame: "frame '",
        AfterFrame: """
            '

            """,
        Footer: "",
        UnixNewLine,
        HasByteOrderMark: false);

    public static ScriptTemplate PowerShell(FrameRate frameRate) => new(
        PowerShellHeader(frameRate),
        PowerShellBeforeFrame,
        PowerShellAfterFrame,
        PowerShellFooter,
        WindowsNewLine,
        HasByteOrderMark: true);

    public static ScriptTemplate Batch(FrameRate frameRate) => new(
        BatchLauncher + PowerShellHeader(frameRate),
        PowerShellBeforeFrame,
        PowerShellAfterFrame,
        PowerShellFooter,
        WindowsNewLine,
        HasByteOrderMark: false);

    // cmd cannot wait for less than a second, so the batch file hands its second half to PowerShell.
    private const string BatchLauncher = """
        @echo off
        set "VIDEO_TO_ASCII_SCRIPT=%~f0"
        powershell -NoProfile -ExecutionPolicy Bypass -Command "$script = [IO.File]::ReadAllText($env:VIDEO_TO_ASCII_SCRIPT, [Text.Encoding]::UTF8); Invoke-Expression $script.Substring($script.IndexOf('#power' + 'shell'))"
        exit /b
        #powershell

        """;

    private const string PowerShellBeforeFrame = """
        Show-Frame @'

        """;

    private const string PowerShellAfterFrame = """

        '@

        """;

    private const string PowerShellFooter = """
        } finally {
            [Console]::Write("$([char]27)[0m$([char]27)[?25h")
        }

        """;

    private static string PowerShellHeader(FrameRate frameRate) => string.Create(CultureInfo.InvariantCulture, $$"""
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        $playback = @{ Shown = 0; Clock = [Diagnostics.Stopwatch]::StartNew() }

        function Show-Frame([string] $text) {
            $wait = $playback.Shown * {{frameRate.FrameDuration.TotalMilliseconds}} - $playback.Clock.Elapsed.TotalMilliseconds
            if ($wait -ge 1) { Start-Sleep -Milliseconds $wait }
            [Console]::Write("$([char]27)[H$text")
            $playback.Shown++
        }

        try {
        [Console]::Write("$([char]27)[?25l$([char]27)[2J")

        """);
}
