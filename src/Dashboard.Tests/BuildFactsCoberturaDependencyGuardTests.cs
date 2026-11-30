namespace Dashboard.Tests;

/// <summary>
/// Guards the spec-level Cobertura dependency in <c>scripts/Write-BuildFacts.ps1</c>: the two derived sections
/// (<c>coverage</c> and <c>complexity</c>) must declare their Cobertura input through the one memoized accessor
/// <c>$coberturaOnce</c>, so <c>Read-CoberturaFile</c> runs at most once per run and the
/// <c>coverage reports</c> SKIP/PASS line is owned by <c>Read-FactSection</c>. The pre-refactor ad-hoc script-scope
/// load block (the <c>$coberturaFailed</c> flag that guarded a duplicated read) must stay gone.
/// </summary>
public class BuildFactsCoberturaDependencyGuardTests
{
    /// <summary>
    /// The raw text of <c>scripts/Write-BuildFacts.ps1</c>, compared in the Ordinal sense.
    /// </summary>
    private static string ScriptText() =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1"));

    private static int Count(string text, string value)
    {
        var count = 0;
        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>
    /// The <c>coverage</c> and <c>complexity</c> spec rows declare their Cobertura input by calling the memoized
    /// accessor, so both derived sections read one shared merge instead of each loading the report itself.
    /// </summary>
    [Fact]
    public void CoverageAndComplexitySpecRowsDeclareTheCoberturaInputViaTheMemo()
    {
        var text = ScriptText();

        Assert.Contains("$coberturaOnce = {", text, StringComparison.Ordinal);
        Assert.Contains("Get-CoverageFact -Cobertura (& $coberturaOnce)", text, StringComparison.Ordinal);
        Assert.Contains("Get-ComplexityFact -Cobertura (& $coberturaOnce)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Read-CoberturaFile</c> is called from exactly one place (inside the memo), besides its definition.
    /// </summary>
    [Fact]
    public void ReadCoberturaFileIsCalledFromTheMemoOnly()
    {
        var text = ScriptText();

        Assert.Equal(1, Count(text, "function Read-CoberturaFile"));
        Assert.Equal(1, Count(text, "Read-CoberturaFile -Directory"));
    }

    /// <summary>
    /// The pre-refactor ad-hoc load block is gone: the <c>$coberturaFailed</c> flag no longer appears.
    /// </summary>
    [Fact]
    public void TheAdHocCoberturaLoadBlockAndItsFailedFlagAreGone()
    {
        Assert.DoesNotContain("$coberturaFailed", ScriptText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>coverage reports</c> SKIP/PASS line is owned by <c>Read-FactSection</c>, called from the memo.
    /// </summary>
    [Fact]
    public void TheCoverageReportsLineIsOwnedByReadFactSection()
    {
        Assert.Contains("Read-FactSection -Name 'coverage reports'", ScriptText(), StringComparison.Ordinal);
    }
}
