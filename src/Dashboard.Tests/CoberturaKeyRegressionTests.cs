namespace Dashboard.Tests;

/// <summary>
/// A guard on the Cobertura merge in <c>scripts/Write-BuildFacts.ps1</c>: the class key must not be built by joining
/// the file's parts into a '|'-delimited string, because a class name that contains '|' collides with a different
/// file/class pair whose parts join to the same string. The merge is expected to key on the parts separately
/// (the refactor replaced the <c>$classKey|...</c> string keys with the parts themselves).
/// </summary>
public class CoberturaKeyRegressionTests
{
    /// <summary>
    /// The script no longer builds pipe-delimited string keys in <c>Merge-CoberturaClass</c>: a leftover
    /// <c>$classKey|</c> literal is the collision-prone pattern this guard exists to remove.
    /// </summary>
    [Fact]
    public void ScriptDoesNotUsePipeDelimitedStringKeysForCoberturaEntries()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotContain("$classKey|", text, StringComparison.Ordinal);
    }

}
