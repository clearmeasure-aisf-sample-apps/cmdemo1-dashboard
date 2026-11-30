namespace Dashboard.Tests;

/// <summary>
/// Guards the CoberturaTotals class in <c>scripts/Write-BuildFacts.ps1</c>: the running totals of the merge used
/// to be a hand-built <c>[PSCustomObject]</c> with lowercase-key access risk; the script must instead define the
/// named <c>CoberturaTotals</c> class with typed dictionary members, construct it from <c>New-CoverageTotals</c>,
/// and have the merge functions read its named members.
/// </summary>
public class CoberturaTotalsGuardTests
{
    /// <summary>
    /// The script defines the <c>CoberturaTotals</c> class: without it, <c>New-CoberturaTotals</c> would fall back
    /// to a hand-built <c>[PSCustomObject]</c> and the merge functions would read keys again.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheCoberturaTotalsClass()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class CoberturaTotals", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>New-CoverageTotals</c> constructs and returns the <c>CoberturaTotals</c> class, not the old hand-built
    /// <c>[PSCustomObject]</c> hashtable of four dictionaries.
    /// </summary>
    [Fact]
    public void NewCoverageTotalsConstructsCoberturaTotalsNotAHandBuiltHashtable()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("return [CoberturaTotals]::new(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("return [PSCustomObject]@{", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Merge-CoberturaClass</c> and <c>Merge-CoverageReport</c> take the totals as <c>[CoberturaTotals]</c>, and
    /// read the named members (<c>$Totals.LineHits</c>, <c>$Totals.BranchesCovered</c>, <c>$Totals.BranchesTotal</c>,
    /// <c>$Totals.Complexity</c>) rather than primitive key access.
    /// </summary>
    [Fact]
    public void MergeFunctionsTakeCoberturaTotalsAndReadNamedMembers()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("param( $class, [CoberturaTotals]$Totals", text, StringComparison.Ordinal);
        Assert.Contains("param( [string]$Path, [CoberturaTotals]$Totals", text, StringComparison.Ordinal);
        Assert.Contains("-dictionary $Totals.LineHits", text, StringComparison.Ordinal);
        Assert.Contains("-dictionary $Totals.BranchesCovered", text, StringComparison.Ordinal);
        Assert.Contains("-dictionary $Totals.BranchesTotal", text, StringComparison.Ordinal);
        Assert.Contains("-dictionary $Totals.Complexity", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>CoberturaTotals</c> class declares its four members with their exact dictionary element types.
    /// </summary>
    [Fact]
    public void CoberturaTotalsDeclaresTypedDictionaryMembers()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        var body = ClassBody(text, "CoberturaTotals");
        Assert.Contains("[System.Collections.Generic.Dictionary[[LineKey], bool]]$LineHits", body, StringComparison.Ordinal);
        Assert.Contains("[System.Collections.Generic.Dictionary[[LineKey], int]]$BranchesCovered", body, StringComparison.Ordinal);
        Assert.Contains("[System.Collections.Generic.Dictionary[[LineKey], int]]$BranchesTotal", body, StringComparison.Ordinal);
        Assert.Contains("[System.Collections.Generic.Dictionary[[MethodKey], int]]$Complexity", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The body of one top-level <c>class</c> of the script: from the line that starts, at column 0, with
    /// <c>class </c><paramref name="className"/>, to the next such line, or to the end of the file.
    /// </summary>
    private static string ClassBody(string text, string className)
    {
        var lines = text.Split('\n');
        var start = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith($"class {className}", StringComparison.Ordinal)) { start = i; break; }
        }
        Assert.True(start >= 0, $"the script does not define class {className}");

        var end = -1;
        for (var i = start + 1; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("class ", StringComparison.Ordinal)) { end = i; break; }
        }
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }
}
