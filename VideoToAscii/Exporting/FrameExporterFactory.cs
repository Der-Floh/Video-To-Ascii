namespace VideoToAscii.Exporting;

internal sealed class FrameExporterFactory : IFrameExporterFactory
{
    private const int BufferSize = 1 << 16;

    public IFrameExporter Create(string path, FrameFormat format)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, BufferSize);

        if (extension == ".sh")
            MakeExecutable(path);

        return extension switch
        {
            ".json" => new JsonFrameExporter(output, format.Colors),
            ".cast" => new CastFrameExporter(output, format),
            ".sh" => new ScriptExporter(output, ScriptTemplate.Shell(format.FrameRate), format.Colors),
            ".ps1" => new ScriptExporter(output, ScriptTemplate.PowerShell(format.FrameRate), format.Colors),
            ".bat" => new ScriptExporter(output, ScriptTemplate.Batch(format.FrameRate), format.Colors),
            _ => new TextFrameExporter(output, format.Colors),
        };
    }

    private static void MakeExecutable(string path)
    {
        const UnixFileMode execute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, File.GetUnixFileMode(path) | execute);
    }
}
