namespace Dashboard.Tests;

/// <summary>The full text of <c>scripts/Write-BuildFacts.ps1</c>, shared by the Write-BuildFacts guard test classes
/// and compared in the Ordinal sense.</summary>
internal static class BuildFactsScriptText
{
    /// <summary>The full text of <c>scripts/Write-BuildFacts.ps1</c>, compared in the Ordinal sense.</summary>
    internal static string ScriptText => File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1"));
}
