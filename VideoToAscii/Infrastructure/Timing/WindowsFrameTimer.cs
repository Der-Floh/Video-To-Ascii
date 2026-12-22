using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Win32.SafeHandles;

using VideoToAscii.Playback;

namespace VideoToAscii.Infrastructure.Timing;

// Thread.Sleep wakes up in steps of up to 15.6 ms on Windows, which is longer than one frame at 60 fps.
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsFrameTimer : IFrameTimer, IDisposable
{
    private const uint HighResolution = 0x0002;
    private const uint AllAccess = 0x1F0003;
    private const uint Infinite = 0xFFFFFFFF;

    private readonly SafeWaitHandle _timer = CreateWaitableTimerEx(0, null, HighResolution, AllAccess);

    public void Wait(TimeSpan duration)
    {
        var relativeDueTime = -duration.Ticks;

        if (!_timer.IsInvalid && SetWaitableTimer(_timer, in relativeDueTime, 0, 0, 0, false))
            WaitForSingleObject(_timer, Infinite);
        else
            Thread.Sleep(duration);
    }

    public void Dispose() => _timer.Dispose();

    [LibraryImport("kernel32", EntryPoint = "CreateWaitableTimerExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeWaitHandle CreateWaitableTimerEx(nint attributes, string? name, uint flags, uint desiredAccess);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWaitableTimer(
        SafeWaitHandle timer, in long dueTime, int period, nint completionRoutine, nint completionArgument, [MarshalAs(UnmanagedType.Bool)] bool resume);

    [LibraryImport("kernel32")]
    private static partial uint WaitForSingleObject(SafeWaitHandle handle, uint milliseconds);
}
