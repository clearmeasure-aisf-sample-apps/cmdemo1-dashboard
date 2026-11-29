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
}
