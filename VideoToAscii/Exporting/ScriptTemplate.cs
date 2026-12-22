using System.Globalization;

namespace VideoToAscii.Exporting;

internal sealed record ScriptTemplate(string Header, string BeforeFrame, string AfterFrame, string Footer, string NewLine, bool HasByteOrderMark)
{
    private const string WindowsNewLine = "\r\n";
    private const string UnixNewLine = "\n";

    // cmd cannot wait for less than a second, so the batch file hands the rest of itself to PowerShell.
    private const string BatchLauncher = """
        @echo off
        set "VIDEO_TO_ASCII_SCRIPT=%~f0"
        powershell -NoProfile -ExecutionPolicy Bypass -Command "$reader = [IO.StreamReader]::new($env:VIDEO_TO_ASCII_SCRIPT, [Text.Encoding]::UTF8); while ($reader.ReadLine() -ne '#player') { }; $player = while (($line = $reader.ReadLine()) -ne '#frames') { $line }; Invoke-Expression ($player -join [Environment]::NewLine)"
        exit /b
        #player

        """;

    private const string PowerShellLauncher = """
        $reader = [IO.StreamReader]::new($PSCommandPath, [Text.Encoding]::UTF8)
        while ($reader.ReadLine() -ne '<#') { }

        """;

    public static ScriptTemplate Shell(FrameFormat format) => new(
        Header: $$"""
            #!/usr/bin/env bash
            frame_us={{Math.Round(format.FrameRate.FrameDuration.TotalMicroseconds)}}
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
        AfterFrame: "'\n",
        Footer: "",
        UnixNewLine,
        HasByteOrderMark: false);

    public static ScriptTemplate PowerShell(FrameFormat format) => new(
        Header: PowerShellLauncher + PowerShellPlayer(format) + "<#\n",
        BeforeFrame: "",
        AfterFrame: "\n",
        Footer: "#>\n",
        WindowsNewLine,
        HasByteOrderMark: true);

    public static ScriptTemplate Batch(FrameFormat format) => new(
        Header: BatchLauncher + PowerShellPlayer(format) + "#frames\n",
        BeforeFrame: "",
        AfterFrame: "\n",
        Footer: "",
        WindowsNewLine,
        HasByteOrderMark: false);

    private static string PowerShellPlayer(FrameFormat format) => string.Create(CultureInfo.InvariantCulture, $$"""
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        $escape = [char] 27
        $shown = 0

        try {
            [Console]::Write("${escape}[?25l${escape}[2J")
            $clock = [Diagnostics.Stopwatch]::StartNew()

            while ($null -ne ($row = $reader.ReadLine()) -and $row -ne '#>') {
                $rows = @($row)
                while ($rows.Count -lt {{format.Size.Rows}}) { $rows += $reader.ReadLine() }

                $wait = $shown * {{format.FrameRate.FrameDuration.TotalMilliseconds}} - $clock.Elapsed.TotalMilliseconds
                if ($wait -ge 1) { Start-Sleep -Milliseconds $wait }
                [Console]::Write("${escape}[H" + ($rows -join [Environment]::NewLine))
                $shown++
            }
        } finally {
            [Console]::Write("${escape}[0m${escape}[?25h")
            $reader.Dispose()
        }

        """);
}
