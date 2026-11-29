namespace Dashboard.Tests;

/// <summary>Pins the one shared route to the repository root that every source and script guard reads through.</summary>
public class TestPathsTests
{
    [Fact]
    public void RepoRootIsTheDirectoryThatHoldsTheSolution()
    {
        var root = TestPaths.RepoRoot();

        Assert.True(Path.IsPathRooted(root));
        Assert.True(File.Exists(Path.Combine(root, "Dashboard.sln")));
        Assert.True(Directory.Exists(Path.Combine(root, "src", "Dashboard.Tests")));
    }
}
