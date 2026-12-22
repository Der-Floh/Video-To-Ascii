using System.ComponentModel;
using System.Diagnostics;

using Microsoft.Win32.SafeHandles;

using VideoToAscii.Repositories;

namespace VideoToAscii.Infrastructure.FFmpeg;

internal sealed class FFmpegStream : IMediaStream
{
    private const int MaxLoggedLines = 5;

    private readonly SafeProcessHandle _process;
    private readonly SafeFileHandle _output;
    private readonly Task<string> _errorLog;
    private readonly Lock _processGate = new();
    private volatile bool _isDisposed;

    private FFmpegStream(SafeProcessHandle process, SafeFileHandle output, Task<string> errorLog)
    {
        _process = process;
        _output = output;
        _errorLog = errorLog;
    }

    public static FFmpegStream Start(string executable, IEnumerable<string> arguments)
    {
        SafeFileHandle.CreateAnonymousPipe(out var output, out var outputWriter);
        SafeFileHandle.CreateAnonymousPipe(out var errors, out var errorWriter);
        using var input = File.OpenNullHandle();
        using (outputWriter)
        using (errorWriter)
        {
            var startInfo = new ProcessStartInfo(executable, arguments)
            {
                StandardInputHandle = input,
                StandardOutputHandle = outputWriter,
                StandardErrorHandle = errorWriter,
                InheritedHandles = [],
            };

            if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
                startInfo.KillOnParentExit = true;

            var process = SafeProcessHandle.Start(startInfo);
            var errorLog = Task.Factory.StartNew(
                () => ReadLastLines(errors), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            return new FFmpegStream(process, output, errorLog);
        }
    }

    public int Read(Span<byte> buffer)
    {
        try
        {
            var count = RandomAccess.Read(_output, buffer, fileOffset: 0);
            if (count == 0)
                ThrowIfFailed();

            return count;
        }
        catch (ObjectDisposedException) when (_isDisposed)
        {
            return 0;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        KillWithChildren();
        _output.Dispose();

        lock (_processGate)
            _process.Dispose();
    }

    private void KillWithChildren()
    {
        // The ffmpeg.exe that Chocolatey installs only launches the real ffmpeg, which would keep running.
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var launcher = Process.GetProcessById(_process.ProcessId);
                launcher.Kill(entireProcessTree: true);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or AggregateException)
            {
            }
        }

        _process.Kill();
    }

    private void ThrowIfFailed()
    {
        lock (_processGate)
        {
            if (_isDisposed)
                return;

            var hasSucceeded = _process.WaitForExit().ExitCode == 0;
            var wasKilledMeanwhile = _isDisposed;
            if (hasSucceeded || wasKilledMeanwhile)
                return;
        }

        throw new VideoToAsciiException($"ffmpeg could not decode the whole file. {_errorLog.Result}".TrimEnd());
    }

    private static string ReadLastLines(SafeFileHandle errors)
    {
        using var reader = new StreamReader(new FileStream(errors, FileAccess.Read, bufferSize: 0));
        var lines = new Queue<string>(MaxLoggedLines);

        while (reader.ReadLine() is { } line)
        {
            if (lines.Count == MaxLoggedLines)
                lines.Dequeue();

            lines.Enqueue(line);
        }

        return string.Join(Environment.NewLine, lines);
    }
}
