namespace Dashboard.Tests;

/// <summary>The shared route from the test's own bin to the repository root.</summary>
internal static class TestPaths
{
    /// <summary>The repository root: walk up from the test's own bin to the directory that holds the solution.</summary>
    internal static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Dashboard.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }

    /// <summary>The text of the script named <paramref name="scriptName" /> under <c>scripts</c> of the repository.</summary>
    internal static string ScriptText(string scriptName)
    {
        return File.ReadAllText(Path.Combine(RepoRoot(), "scripts", scriptName));
    }

    /// <summary>The lines of the script named <paramref name="scriptName" /> under <c>scripts</c> of the repository.</summary>
    internal static string[] ScriptLines(string scriptName)
    {
        return File.ReadAllLines(Path.Combine(RepoRoot(), "scripts", scriptName));
    }

    /// <summary>The file names of the files under <c>src/Dashboard</c> of the repository (or under <paramref name="src" />
    /// when given) whose extension is one of <paramref name="extensions"/>, that say <paramref name="needle"/> on a line
    /// that is not a <c>///</c> doc-comment line; files under an <c>obj/</c> or a <c>bin/</c> directory are excluded.</summary>
    internal static List<string> FilesSaying(string needle, string? src = null, params string[] extensions)
    {
        var root = src ?? Path.Combine(RepoRoot(), "src", "Dashboard");
        return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(file => extensions.Contains(Path.GetExtension(file).TrimStart('.'), StringComparer.Ordinal))
            .Where(file => !IsBuildArtifact(file))
            .Where(file => File.ReadLines(file).Any(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal)
                && line.Contains(needle, StringComparison.Ordinal)))
            .Select(file => Path.GetFileName(file)!)
            .ToList();
    }

    /// <summary>True when <paramref name="file" /> sits under an <c>obj/</c> or a <c>bin/</c> directory.</summary>
    private static bool IsBuildArtifact(string file)
    {
        return file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}
