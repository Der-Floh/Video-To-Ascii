namespace VideoToAscii.Infrastructure.Installation;

internal sealed class UserPathRegistration(IUserPathStore store, string folder)
{
    private readonly string _folder = Path.TrimEndingDirectorySeparator(folder);

    public void Register()
    {
        var path = store.Read();
        if (!PathEntries.Contains(path, _folder))
            store.Write(PathEntries.Append(path, _folder));
    }

    public void Unregister()
    {
        var path = store.Read();
        if (PathEntries.Contains(path, _folder))
            store.Write(PathEntries.Remove(path, _folder));
    }
}
