namespace VideoToAscii.Infrastructure.Installation;

internal static class PathEntries
{
    private const char Separator = ';';

    public static bool Contains(string path, string folder) =>
        path.Split(Separator).Any(entry => AreSameFolder(entry, folder));

    public static string Append(string path, string folder)
    {
        if (path is "")
            return folder;

        return path.EndsWith(Separator) ? path + folder + Separator : path + Separator + folder;
    }

    public static string Remove(string path, string folder) =>
        string.Join(Separator, path.Split(Separator).Where(entry => !AreSameFolder(entry, folder)));

    private static bool AreSameFolder(string first, string second) =>
        string.Equals(Normalize(first), Normalize(second), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string entry) =>
        Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"')).TrimEnd('\\', '/');
}
