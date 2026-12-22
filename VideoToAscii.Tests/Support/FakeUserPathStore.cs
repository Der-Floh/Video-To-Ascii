using VideoToAscii.Infrastructure.Installation;

namespace VideoToAscii.Tests.Support;

internal sealed class FakeUserPathStore : IUserPathStore
{
    public string Value { get; set; } = "";

    public int WriteCount { get; private set; }

    public string Read() => Value;

    public void Write(string path)
    {
        Value = path;
        WriteCount++;
    }
}
