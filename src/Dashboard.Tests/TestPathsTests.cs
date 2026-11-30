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

    /// <summary><see cref="TestPaths.FilesSaying" /> names the files that say the needle on a code line: a file under
    /// an <c>obj/</c> or a <c>bin/</c> directory, and a file that says it only on a <c>///</c> doc-comment line, are
    /// both left out.</summary>
    [Fact]
    public void FilesSayingExcludesObjAndBinAndSkipsDocCommentLines()
    {
        var root = Directory.CreateTempSubdirectory("testpaths-").FullName;

        try
        {
            File.WriteAllText(Path.Combine(root, "SaysIt.cs"), "var words = \"needle words\";\n");
            File.WriteAllText(Path.Combine(root, "DocOnly.cs"), "/// needle words\n");
            File.WriteAllText(Path.Combine(root, "notes.txt"), "needle words\n");

            var obj = Path.Combine(root, "obj");
            Directory.CreateDirectory(obj);
            File.WriteAllText(Path.Combine(obj, "InObj.cs"), "var words = \"needle words\";\n");

            var bin = Path.Combine(root, "bin");
            Directory.CreateDirectory(bin);
            File.WriteAllText(Path.Combine(bin, "InBin.cs"), "var words = \"needle words\";\n");

            Assert.Equal(["SaysIt.cs"], TestPaths.FilesSaying("needle words", root, "cs"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary><see cref="TestPaths.ReadScriptText" /> reads the script placed under <c>scripts</c> of the repository,
    /// returning exactly the full text of <c>&lt;RepoRoot&gt;/scripts/Write-BuildFacts.ps1</c>.</summary>
    [Fact]
    public void ReadScriptTextReadsAScriptPlacedUnderScripts()
    {
        var expected = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1"));

        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Equal(expected, text);
        Assert.NotEmpty(text);
    }
}
