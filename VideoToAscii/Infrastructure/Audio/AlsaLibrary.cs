using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using VideoToAscii.Models;

namespace VideoToAscii.Infrastructure.Audio;

internal static unsafe partial class AlsaLibrary
{
    private const string Library = "libasound.so.2";
    private const int PlaybackStream = 0;
    private const int BlockingMode = 0;
    private const int Signed16BitLittleEndian = 2;
    private const int InterleavedAccess = 3;

    public static bool TryOpenDefaultDevice(TimeSpan latency, out nint device)
    {
        device = 0;

        try
        {
            SetErrorHandler(&IgnoreMessage);

            if (Open(out device, "default", PlaybackStream, BlockingMode) < 0)
                return false;

            if (SetParameters(
                device, Signed16BitLittleEndian, InterleavedAccess, AudioFormat.Channels, AudioFormat.SampleRate, allowResampling: 1, (uint)latency.TotalMicroseconds) >= 0)
            {
                return true;
            }

            Close(device);
            return false;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
    }

    public static nint Write(nint device, ReadOnlySpan<byte> samples, nuint frames)
    {
        fixed (byte* start = samples)
            return WriteInterleaved(device, start, frames);
    }

    [LibraryImport(Library, EntryPoint = "snd_pcm_delay")]
    public static partial int GetDelay(nint device, out nint frames);

    [LibraryImport(Library, EntryPoint = "snd_pcm_recover")]
    public static partial int Recover(nint device, int error, int silent);

    [LibraryImport(Library, EntryPoint = "snd_pcm_drop")]
    public static partial int Drop(nint device);

    [LibraryImport(Library, EntryPoint = "snd_pcm_close")]
    public static partial int Close(nint device);

    [LibraryImport(Library, EntryPoint = "snd_pcm_open", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Open(out nint device, string name, int stream, int mode);

    [LibraryImport(Library, EntryPoint = "snd_pcm_set_params")]
    private static partial int SetParameters(
        nint device, int format, int access, uint channels, uint sampleRate, int allowResampling, uint latencyMicroseconds);

    [LibraryImport(Library, EntryPoint = "snd_pcm_writei")]
    private static partial nint WriteInterleaved(nint device, byte* samples, nuint frames);

    // ALSA prints its warnings straight into the terminal, on top of the picture, unless a handler takes them.
    [LibraryImport(Library, EntryPoint = "snd_lib_error_set_handler")]
    private static partial int SetErrorHandler(delegate* unmanaged[Cdecl]<byte*, int, byte*, int, byte*, void> handler);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void IgnoreMessage(byte* file, int line, byte* function, int error, byte* format)
    {
    }
}
