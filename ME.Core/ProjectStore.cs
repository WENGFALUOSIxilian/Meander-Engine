namespace ME.Core;

public sealed record ProjectEntry(string Path, string Name, bool IsDirectory);

public sealed class ProjectStore
{
    public string Root { get; }

    public ProjectStore(string appDataPath)
    {
        Root = Path.GetFullPath(Path.Combine(appDataPath, "MEProjects", "MyProject"));
        Directory.CreateDirectory(Root);
        Validate(Root);
        foreach (var name in new[] { "Assets", "Scripts", "Images", "Resources" })
        {
            var path = Validate(Path.Combine(Root, name));
            Directory.CreateDirectory(path);
        }
    }

    public string Validate(string path)
    {
        var full = Path.GetFullPath(path);
        var relative = Path.GetRelativePath(Root, full);
        if (Path.IsPathRooted(relative) || relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new IOException("路径超出项目目录。");
        var current = Root;
        EnsureNotLink(current);
        if (relative != ".")
        {
            foreach (var part in relative.Split(Path.DirectorySeparatorChar))
            {
                current = Path.Combine(current, part);
                EnsureNotLink(current);
            }
        }
        return full;
    }

    private static void EnsureNotLink(string path)
    {
        // App-private projects must not traverse symbolic links, including broken links.
        if (new FileInfo(path).LinkTarget is not null || new DirectoryInfo(path).LinkTarget is not null)
            throw new IOException("不支持符号链接。");
    }

    public string Parent(string path)
    {
        path = Validate(path);
        return path == Root ? Root : Validate(Path.GetDirectoryName(path)!);
    }

    public string DisplayPath(string path)
    {
        var relative = Path.GetRelativePath(Root, Validate(path));
        return relative == "." ? "MyProject" : "MyProject/" + relative.Replace(Path.DirectorySeparatorChar, '/');
    }

    public IReadOnlyList<ProjectEntry> List(string path)
    {
        path = Validate(path);
        return Directory.EnumerateFileSystemEntries(path)
            .Select(p => new ProjectEntry(p, Path.GetFileName(p), Directory.Exists(p)))
            .OrderByDescending(p => p.IsDirectory)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public string Create(string directory, string name, bool folder)
    {
        directory = Validate(directory);
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains('/') || name.Contains('\\'))
            throw new ArgumentException("名称无效。");
        if (!folder && string.IsNullOrEmpty(Path.GetExtension(name))) name += ".mgs";
        var path = Validate(Path.Combine(directory, name));
        if (Directory.Exists(path) || File.Exists(path))
            throw new IOException("同名项目已存在。");
        if (folder) Directory.CreateDirectory(path);
        else using (File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        return path;
    }

    public static bool SupportsScript(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".mgs" or ".mgc" or ".txt";
}
