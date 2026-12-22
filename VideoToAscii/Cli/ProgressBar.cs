using System.Globalization;

namespace VideoToAscii.Cli;

internal sealed class ProgressBar(TextWriter output, TimeProvider time) : IProgress<double>, IDisposable
{
    private const int Width = 20;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromMilliseconds(100);

    private long? _updatedAt;

    public void Report(double fraction)
    {
        if (_updatedAt is { } updatedAt && time.GetElapsedTime(updatedAt) < UpdateInterval)
            return;

        _updatedAt = time.GetTimestamp();

        var filled = (int)(fraction * Width);
        var bar = new string('█', filled) + new string('░', Width - filled);
        output.Write(string.Create(CultureInfo.InvariantCulture, $"\r  |{bar}| {fraction * 100:0.0}%"));
    }

    public void Dispose()
    {
        if (_updatedAt is not null)
            output.Write($"\r{new string(' ', Width + 12)}\r");
    }
}
