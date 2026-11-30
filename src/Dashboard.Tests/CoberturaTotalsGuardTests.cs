namespace Dashboard.Tests;

/// <summary>
/// Guards the CoberturaTotals class in <c>scripts/Write-BuildFacts.ps1</c>: the running totals of the merge used
/// to be a hand-built <c>[PSCustomObject]</c> with lowercase-key access risk; the script must instead define the
/// named <c>CoberturaTotals</c> class with typed dictionary members, construct it from <c>New-MergeTotals</c>,
/// and have the merge functions read its named members.
/// </summary>
public class CoberturaTotalsGuardTests
{
    /// <summary>
    /// The script defines the <c>CoberturaTotals</c> class: without it, <c>New-MergeTotals</c> would fall back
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
    /// The totals are constructed directly as <c>[CoberturaTotals]::new()</c>, not via a factory function
    /// and not as the old hand-built <c>[PSCustomObject]</c> hashtable of four dictionaries.
    /// </summary>
    [Fact]
    public void TotalsAreConstructedDirectlyNotViaAFactorFunction()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("[CoberturaTotals]::new()", text, StringComparison.Ordinal);
        Assert.DoesNotContain("function New-MergeTotals", text, StringComparison.Ordinal);
        Assert.DoesNotContain("return [PSCustomObject]@{", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Merge-CoberturaClass</c>, <c>Merge-CoverageReport</c>, <c>Merge-CoberturaLines</c>, and
    /// <c>Merge-CoberturaMethods</c> take the totals as <c>[CoberturaTotals]</c>, and the merge call sites use
    /// the typed <c>$Totals.AddLine</c>, <c>$Totals.AddBranches</c>, and <c>$Totals.AddComplexity</c> methods
    /// rather than primitive key access or scattered <c>Merge-DictionaryValue</c> calls.
    /// </summary>
    [Fact]
    public void MergeFunctionsTakeCoberturaTotalsAndUseTypedAddMethods()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("param( $class, [CoberturaTotals]$Totals", text, StringComparison.Ordinal);
        Assert.Contains("param( [string]$Path, [CoberturaTotals]$Totals", text, StringComparison.Ordinal);
        Assert.Contains("$Totals.AddLine(", text, StringComparison.Ordinal);
        Assert.Contains("$Totals.AddBranches(", text, StringComparison.Ordinal);
        Assert.Contains("$Totals.AddComplexity(", text, StringComparison.Ordinal);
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
