namespace Dashboard.Tests;

/// <summary>
/// Guards the spec-level Cobertura dependency in <c>scripts/Write-BuildFacts.ps1</c>: the two derived sections
/// (<c>coverage</c> and <c>complexity</c>) must declare their Cobertura input through the one memoized accessor
/// <c>Get-CoberturaMemo</c>, so <c>Read-CoberturaFile</c> runs at most once per run and the hand-written
/// <c>SKIP</c>/<c>PASS coverage reports</c> lines are owned by that memo. The pre-refactor ad-hoc script-scope load
/// block (the <c>$coberturaFailed</c> flag that guarded a duplicated read) must be gone.
/// </summary>
public class BuildFactsCoberturaDependencyGuardTests
{
    /// <summary>
    /// The raw text of <c>scripts/Write-BuildFacts.ps1</c>: the single accessor every assertion in this class reads
    /// the script through, compared in the Ordinal sense on the raw script text.
    /// </summary>
    private static string ScriptText() =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1"));

    /// <summary>
    /// The <c>coverage</c> and <c>complexity</c> spec rows declare their Cobertura input by calling the memoized
    /// accessor <c>Get-CoberturaMemo</c> (which <c>Read-CoberturaFile</c> feeds a single time), so both derived
    /// sections read one shared merge instead of each loading the report itself.
    /// </summary>
    [Fact]
    public void CoverageAndComplexitySpecRowsDeclareTheCoberturaInputViaTheMemo()
    {
        var text = ScriptText();

        Assert.Contains("function Get-CoberturaMemo", text, StringComparison.Ordinal);
        Assert.Contains("name = 'coverage'", text, StringComparison.Ordinal);
        Assert.Contains("name = 'complexity'", text, StringComparison.Ordinal);
        Assert.Contains("Get-CoverageFact -Cobertura (Get-CoberturaMemo)", text, StringComparison.Ordinal);
        Assert.Contains("Get-ComplexityFact -Cobertura (Get-CoberturaMemo)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The pre-refactor ad-hoc load block is gone: the <c>$coberturaFailed</c> flag (and the duplicated read it
    /// guarded) no longer appears, so the memo is the single owner of the one Cobertura read.
    /// </summary>
    [Fact]
    public void TheAdHocCoberturaLoadBlockAndItsFailedFlagAreGone()
    {
        var text = ScriptText();

        Assert.DoesNotContain("$coberturaFailed", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The hand-written <c>SKIP</c>/<c>PASS coverage reports</c> lines are owned by the memo: their wording is
    /// preserved verbatim in the script (written from the memo's <c>Write-LogLine</c> calls), not from a deleted
    /// ad-hoc block.
    /// </summary>
    [Fact]
    public void TheHandWrittenSkipAndPassCoverageReportLinesAreOwnedByTheMemo()
    {
        var text = ScriptText();

        Assert.Contains("function Get-CoberturaMemo", text, StringComparison.Ordinal);
        Assert.Contains("SKIP coverage reports:", text, StringComparison.Ordinal);
        Assert.Contains("PASS coverage reports", text, StringComparison.Ordinal);
    }
}
