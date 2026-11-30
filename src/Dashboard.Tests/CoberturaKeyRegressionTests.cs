namespace Dashboard.Tests;

/// <summary>
/// Guards on the Cobertura merge in <c>scripts/Write-BuildFacts.ps1</c>: the keys must be the <c>LineKey</c> and
/// <c>MethodKey</c> value objects, never '|'-joined strings, because a class name that contains '|' collides with
/// a different file/class pair whose parts join to the same string; and the merge must fold repeated keys through
/// <c>Merge-DictionaryValue</c> with the per-key max policy, never a direct last-wins index assignment.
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

    /// <summary>
    /// The methods loop in <c>Merge-CoberturaClass</c> no longer assigns the <c>Complexity</c> dictionary by
    /// direct index (the last-wins pattern); it must go through <c>Merge-DictionaryValue</c> with the per-key max
    /// policy, so a method present in more than one Cobertura report keeps the maximum complexity.
    /// </summary>
    [Fact]
    public void MethodsLoopDoesNotAssignComplexityByDirectIndex()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"Complexity\s*\[[^\]]*\]\s*=", System.Text.RegularExpressions.RegexOptions.Singleline), text);
    }

    /// <summary>
    /// Guard against the last-wins complexity merge: the loop in <c>Merge-CoberturaClass</c> must not write
    /// <c>$Totals.Complexity</c> via a bare index assignment; it must call <c>Merge-DictionaryValue</c> with
    /// <c>-dictionary $Totals.Complexity</c> so repeated method keys fold by per-key max instead of last-wins.
    /// </summary>
    [Fact]
    public void ComplexityMergeUsesMergeDictionaryValueNotBareIndexAssignment()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"^\s*\$Totals\.Complexity\[\["), text);
        Assert.Contains("-dictionary $Totals.Complexity", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The merge keys are the <c>LineKey</c> and <c>MethodKey</c> value objects derived from the shared
    /// <c>ValueObjectBase</c>; the old single <c>StringKey</c> class is gone.
    /// </summary>
    [Fact]
    public void ScriptDefinesLineKeyAndMethodKeyNotStringKey()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class LineKey", text, StringComparison.Ordinal);
        Assert.Contains("class MethodKey", text, StringComparison.Ordinal);
        Assert.DoesNotContain("class StringKey", text, StringComparison.Ordinal);
    }

}
