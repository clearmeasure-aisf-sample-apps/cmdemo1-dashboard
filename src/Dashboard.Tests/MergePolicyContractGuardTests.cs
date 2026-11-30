namespace Dashboard.Tests;

/// <summary>
/// Guards the EXPLICIT merge-policy contract in <c>scripts/Write-BuildFacts.ps1</c>: the <c>CoberturaTotals</c>
/// class owns the four merge dictionaries and exposes typed <c>AddLine</c>, <c>AddBranches</c>, and
/// <c>AddComplexity</c> methods that apply the merge policies (first-or-true for line hits, max for branch
/// counts and complexity) internally. The old scattered <c>Merge-DictionaryValue</c> call sites, the
/// <c>MergeInput</c> wrapper class, and the <c>$mergeMax</c> / <c>$mergeFirstOrTrue</c> scriptblocks are gone —
/// the policy is a member of the totals class, not a scriptblock passed at the call site.
/// </summary>
public class MergePolicyContractGuardTests
{
    /// <summary>
    /// The script defines the <c>CoberturaTotals</c> class with typed <c>AddLine</c>, <c>AddBranches</c>, and
    /// <c>AddComplexity</c> methods: without them the merge policies would be applied at scattered call sites
    /// rather than owned by the totals class.
    /// </summary>
    [Fact]
    public void CoberturaTotalsDefinesTypedAddMethods()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class CoberturaTotals", text, StringComparison.Ordinal);
        Assert.Contains("AddLine([LineKey]", text, StringComparison.Ordinal);
        Assert.Contains("AddBranches([LineKey]", text, StringComparison.Ordinal);
        Assert.Contains("AddComplexity([MethodKey]", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The Add methods are <c>[void]</c> with typed parameters: <c>AddLine</c> takes a <c>[bool]</c> hit,
    /// <c>AddBranches</c> takes two <c>[int]</c> counts, and <c>AddComplexity</c> takes an <c>[int]</c> — the
    /// merge policy is applied from typed values, never from untyped <c>[object]</c> pairs.
    /// </summary>
    [Fact]
    public void AddMethodsAreVoidWithTypedParameters()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("[void] AddLine", text, StringComparison.Ordinal);
        Assert.Contains("[bool]$hit", text, StringComparison.Ordinal);
        Assert.Contains("[void] AddBranches", text, StringComparison.Ordinal);
        Assert.Contains("[int]$covered", text, StringComparison.Ordinal);
        Assert.Contains("[int]$total", text, StringComparison.Ordinal);
        Assert.Contains("[void] AddComplexity", text, StringComparison.Ordinal);
        Assert.Contains("[int]$complexity", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The old <c>Merge-DictionaryValue</c> function, the <c>MergeInput</c> wrapper class, and the
    /// <c>$mergeMax</c> / <c>$mergeFirstOrTrue</c> policy scriptblocks are all gone: the merge machinery is
    /// collapsed into the typed Add* methods, not re-contracted around a scriptblock policy.
    /// </summary>
    [Fact]
    public void TheOldMergeMachineryIsGone()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotContain("function Merge-DictionaryValue", text, StringComparison.Ordinal);
        Assert.DoesNotContain("class MergeInput", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$mergeMax", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$mergeFirstOrTrue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The merge call sites use the typed Add* methods on <c>$Totals</c>: <c>$Totals.AddLine</c>,
    /// <c>$Totals.AddBranches</c>, and <c>$Totals.AddComplexity</c> appear in the script, and no
    /// <c>Merge-DictionaryValue</c> call remains at a merge site.
    /// </summary>
    [Fact]
    public void TheCallSitesUseTypedAddMethods()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("$Totals.AddLine(", text, StringComparison.Ordinal);
        Assert.Contains("$Totals.AddBranches(", text, StringComparison.Ordinal);
        Assert.Contains("$Totals.AddComplexity(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Merge-DictionaryValue -dictionary", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The merge policies are applied inside the class methods via <c>TryGetValue</c>: a key that is not
    /// present yet is stored as-is, and a key that is present is merged with the known value — the
    /// first-or-true and max logic lives in the class, not in a scriptblock.
    /// </summary>
    [Fact]
    public void TheMergePoliciesAreAppliedInternallyViaTryGetValue()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("$this.LineHits.TryGetValue", text, StringComparison.Ordinal);
        Assert.Contains("$this.BranchesCovered.TryGetValue", text, StringComparison.Ordinal);
        Assert.Contains("$this.BranchesTotal.TryGetValue", text, StringComparison.Ordinal);
        Assert.Contains("$this.Complexity.TryGetValue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>New-MergeTotals</c> factory is gone: the totals are constructed directly as
    /// <c>[CoberturaTotals]::new()</c>, matching the class name.
    /// </summary>
    [Fact]
    public void TheOldFactoryFunctionIsGone()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotContain("function New-MergeTotals", text, StringComparison.Ordinal);
        Assert.Contains("[CoberturaTotals]::new()", text, StringComparison.Ordinal);
    }
}
