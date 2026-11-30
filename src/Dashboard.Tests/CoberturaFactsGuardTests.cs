namespace Dashboard.Tests;

/// <summary>
/// Guards the split Cobertura value-object shape in <c>scripts/Write-BuildFacts.ps1</c>: the merged report used to
/// be a plain mixed hashtable (lowercase string keys alongside a <c>Complexity</c> array), and readers reached into
/// it by primitive key access; a key miss under <c>Set-StrictMode</c> or a renamed key fails silently instead of
/// at the read site. The script must instead define the split value objects — <c>CoberturaFacts</c> (which nests a
/// <c>Coverage</c> <c>CoverageCounts</c> and a <c>Complexity</c> <c>ComplexityCounts</c>) — return it from
/// <c>Read-CoberturaFile</c>, and read it by named member in <c>Get-CoverageFact</c> and <c>Get-ComplexityFact</c>.
/// </summary>
public class CoberturaFactsGuardTests
{
    /// <summary>
    /// The script defines the split value-object classes: <c>CoberturaFacts</c> plus the <c>CoverageCounts</c> and
    /// <c>ComplexityCounts</c> it nests. Without them, <c>Read-CoberturaFile</c> would fall back to a hashtable and
    /// the named-member reads below would be reading keys again.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheCoberturaFactsSplitValueObjectClasses()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class CoberturaFacts", text, StringComparison.Ordinal);
        Assert.Contains("class CoverageCounts", text, StringComparison.Ordinal);
        Assert.Contains("class ComplexityCounts", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Read-CoberturaFile</c> constructs and returns the <c>CoberturaFacts</c> value object, and the old mixed
    /// hashtable tail (the <c>complexity      = @($totals.Complexity.Values)</c> key) is gone: a leftover hashtable
    /// return would reintroduce the primitive key reads the value object exists to remove.
    /// </summary>
    [Fact]
    public void ReadCoberturaFileReturnsTheCoberturaFactsValueObjectNotAHashtable()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("return [CoberturaFacts]::new(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("complexity      = @($totals.Complexity.Values)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Get-CoverageFact</c> and <c>Get-ComplexityFact</c> read named members of the split value object, not
    /// primitive hashtable keys: coverage facts read the nested <c>$Cobertura.Coverage</c> <c>CoverageCounts</c>
    /// (<c>Lines</c>/<c>LinesCovered</c> and <c>Branches</c>/<c>BranchesCovered</c>) and the complexity fact reads
    /// the nested <c>$Cobertura.Complexity.MethodComplexities</c>. A leftover flat <c>$Cobertura.Lines</c> or
    /// <c>$Cobertura.MethodComplexities</c> is the flat key access the split exists to replace.
    /// </summary>
    [Fact]
    public void CoverageAndComplexityFactsReadNamedMembersNotHashtableKeys()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("$Cobertura.Coverage.Lines", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.Coverage.LinesCovered", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.Coverage.Branches", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.Coverage.BranchesCovered", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.Complexity.MethodComplexities", text, StringComparison.Ordinal);

        Assert.DoesNotContain("$Cobertura.Lines", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$Cobertura.LinesCovered", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$Cobertura.MethodComplexities", text, StringComparison.Ordinal);
    }

}
