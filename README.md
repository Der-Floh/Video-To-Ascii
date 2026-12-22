# <img src="https://raw.githubusercontent.com/Der-Floh/Video-To-Ascii/refs/heads/main/VideoToAscii/Resources/icon.png" height="30"> Video-To-Ascii

[![GitHub release)](https://img.shields.io/github/v/release/Der-Floh/Video-To-Ascii)](https://github.com/Der-Floh/Video-To-Ascii/releases/latest)
[![GitHub downloads](https://img.shields.io/github/downloads/Der-Floh/Video-To-Ascii/latest/total)](https://github.com/Der-Floh/Video-To-Ascii/releases/latest)
[![GitHub issues](https://img.shields.io/github/issues/Der-Floh/Video-To-Ascii)](https://github.com/Der-Floh/Video-To-Ascii/issues)

Plays videos as ASCII art in your terminal, with synchronized sound.

## Overview

Video-To-Ascii turns video files into ASCII art, live in the console. It is a single small executable for Windows and Linux that needs no .NET runtime.
You can also export the result to formats like `.json`, `.ps1`, `.sh` or `.cast`.

Thanks to [Joel Ibaceta/video-to-ascii](https://github.com/joelibaceta/video-to-ascii) for the original project.

## Features

- Sound and picture stay in sync, even on a slow terminal
- Frames are prepared ahead of time for smooth playback
- Four rendering strategies, from plain ASCII to `half-block` with four times the detail
- Any number of colors, from millions down to a handful, always picked to match the scene
- Pause, seek and change the volume with the keyboard
- Hardware decoding where available
- Plays every format your FFmpeg installation supports
- Export to files that play back on their own

## Requirements

- [FFmpeg](https://ffmpeg.org/) (`ffmpeg` and `ffprobe`), either in your `PATH` or next to the executable
- A terminal with 24-bit color and Unicode support, for example Windows Terminal or `cmd` on Windows 10 and later

## Installation

[![Chocolatey](https://img.shields.io/badge/chocolatey-under_moderation-80B5E3)](https://community.chocolatey.org/packages/videotoascii)
[![Scoop](https://img.shields.io/badge/scoop-available-4CA146)](https://github.com/Der-Floh/scoop-bucket?tab=readme-ov-file#available-apps)
[![WinGet](https://img.shields.io/badge/winget-available-0063B1)](https://winget.run/search?query=videotoascii)

### <img src="https://upload.wikimedia.org/wikipedia/commons/4/48/Chocolatey_icon.svg" height="16"> Chocolatey

Install Chocolatey and open a terminal:
```bash
choco install videotoascii
```

### <img src="https://avatars.githubusercontent.com/u/16618068" height="16"> Scoop

Install Scoop and add my Scoop bucket:
```bash
scoop bucket add der_floh https://github.com/der-floh/scoop-bucket
```

Then install the tool:
```bash
scoop install videotoascii
```

### <img src="https://raw.githubusercontent.com/microsoft/winget-cli/master/.github/images/WindowsPackageManager_Assets/ICO/PNG/_64.png" height="16"> WinGet

Install WinGet and run in a terminal:
```bash
winget install videotoascii
```

### Releases

Download the latest [Release](https://github.com/Der-Floh/Video-To-Ascii/releases/latest) for Windows or Linux (x64 or ARM64), unpack it and run it. FFmpeg has to be installed separately.

## Usage

### Options

```
videotoascii <video> [options]

Options:
  -s, --strategy <name>            Rendering strategy (default: half-block)
                                   Available: half-block, filled-ascii, ascii-color, just-ascii
  --colors <number>                Largest number of colors, for example 256 or 16
                                   (default: 0, as many as the terminal can show)
  -o, --output <path>              Export to a file instead of playing
  --no-audio                       Play without sound
  --volume <percent>               Volume from 0 to 100 (default: 100)
  --start <time>                   Start position, for example 90 or 1:30
  --loop                           Repeat until stopped
  --fps <number>                   Limit the frame rate (default: source rate, at most 60)
  --size <columns x rows>          Picture size, for example 120x30 (default: terminal size)
  --buffer <seconds>               How much to prepare ahead (default: 1)
  --hwaccel <auto|none>            Decode on the graphics card if possible (default: auto)
  --stats                          Show A/V offset, dropped frames and buffer level
  -f, --file <path>                The video, if you prefer to name it
  --help                           Display help information
```

### Open videos from the Windows Explorer

Right-click a video, choose **Open with** > **Choose another app** and select `VideoToAscii.exe`. The video plays in its own window, which closes at the end. Dropping a video onto `VideoToAscii.exe` works too.

### Keys

| Key | Action |
|---|---|
| Space | Pause or continue |
| Left / Right | Go back or forward 5 seconds |
| Up / Down | Change the volume |
| M | Mute or unmute |
| Q / Esc | Quit |

### Strategies

| Strategy | Look |
|---|---|
| `half-block` | Two pixels per character, the most detailed picture |
| `filled-ascii` | Colored blocks: `░▒▓█` |
| `ascii-color` | Colored characters: `.*es◍` |
| `just-ascii` | Plain characters without color: `.:!+*e$@8` |

### Export formats

| Extension | Result |
|---|---|
| `.sh` | Bash script that plays the video |
| `.ps1`, `.bat` | PowerShell script or batch file that plays the video |
| `.cast` | Recording for [asciinema](https://asciinema.org/), can be embedded in web pages |
| `.json` | List of frames, each a list of text rows |
| `.txt` | All frames below each other |

### Examples

```bash
# Play a video
videotoascii video.mp4

# Play as classic ASCII art without sound
videotoascii video.mp4 -s just-ascii --no-audio

# Use only 16 colors
videotoascii video.mp4 --colors 16

# Start at 1:30 and repeat until stopped
videotoascii video.mp4 --start 1:30 --loop

# Export 10 frames per second at a fixed size
videotoascii video.mp4 -o video.cast --fps 10 --size 120x34
```

## Building

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and FFmpeg.

```bash
# Run from source
dotnet run --project VideoToAscii -- video.mp4

# Run the tests
dotnet test --solution VideoToAscii.slnx

# Create the standalone executable
dotnet publish VideoToAscii/VideoToAscii.csproj -c Release -r win-x64
```

Creating the executable also requires a C++ toolchain: on Windows the Visual Studio workload "Desktop development with C++", on Linux `clang`.

## Acknowledgments

- [Joel Ibaceta/video-to-ascii](https://github.com/joelibaceta/video-to-ascii) for the original project

<br>

[!["Buy me a Floppy Disk"](https://www.buymeacoffee.com/assets/img/custom_images/orange_img.png)](https://www.buymeacoffee.com/der_floh)
