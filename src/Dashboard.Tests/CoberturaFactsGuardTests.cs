namespace Dashboard.Tests;

/// <summary>
/// Guards the Cobertura value-object refactor in <c>scripts/Write-BuildFacts.ps1</c>: the merged report used to be a
/// plain mixed hashtable (lowercase string keys alongside a <c>Complexity</c> array), and readers reached into it by
/// primitive key access; a key miss under <c>Set-StrictMode</c> or a renamed key fails silently instead of at the
/// read site. The script must instead define the <c>CoberturaFacts</c> class, return it from <c>Read-CoberturaFile</c>,
/// and read it by named member in <c>Get-CoverageFact</c> and <c>Get-ComplexityFact</c>.
/// </summary>
public class CoberturaFactsGuardTests
{
    /// <summary>
    /// The script defines the <c>CoberturaFacts</c> value-object class: without it, <c>Read-CoberturaFile</c> would
    /// fall back to a hashtable and the named-member reads below would be reading keys again.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheCoberturaFactsClass()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class CoberturaFacts", text, StringComparison.Ordinal);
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
    /// <c>Get-CoverageFact</c> and <c>Get-ComplexityFact</c> read named members of the value object, not primitive
    /// hashtable keys: a leftover lowercase <c>$Cobertura.lines</c> or <c>$Cobertura.complexity.Count</c> is the key
    /// access the class exists to replace (the class property is the capitalized <c>MethodComplexities</c>).
    /// </summary>
    [Fact]
    public void CoverageAndComplexityFactsReadNamedMembersNotHashtableKeys()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.DoesNotContain("$Cobertura.lines", text, StringComparison.Ordinal);
        Assert.DoesNotContain("$Cobertura.complexity.Count", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.Lines", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.LinesCovered", text, StringComparison.Ordinal);
        Assert.Contains("$Cobertura.MethodComplexities", text, StringComparison.Ordinal);
    }

}
