namespace VideoToAscii.Tests.Support;

public sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("videotoascii-tests-").FullName;

    public string CreateFile(string name, string content = "")
    {
        var filePath = GetPath(name);
        File.WriteAllText(filePath, content);
        return filePath;
    }

    public string GetPath(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
