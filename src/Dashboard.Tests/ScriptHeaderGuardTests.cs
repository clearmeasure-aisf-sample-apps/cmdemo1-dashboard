namespace Dashboard.Tests;

/// <summary>
/// A guard on the required header lines of every <c>*.ps1</c> directly under <c>scripts/</c>: a shebang that makes the
/// file run under PowerShell Core, a <c>#Requires</c> that pins the minimum version, and the strict-mode and
/// error-action lines that keep a script from failing quietly. A script missing any of them is named here, by file
/// and by the line it lacks.
/// </summary>
public class ScriptHeaderGuardTests
{
    /// <summary>The required header lines in one list: the description the assertions print, and the line (or, for
    /// the two position-bound rules, the exact text the rule looks for).</summary>
    private static readonly (string Description, string Line)[] RequiredHeaderLines =
    [
        ("a first line that is exactly #!/usr/bin/env pwsh", "#!/usr/bin/env pwsh"),
        ("#Requires -Version 7.4 within the first five lines", "#Requires -Version 7.4"),
        ("Set-StrictMode -Version Latest", "Set-StrictMode -Version Latest"),
        ("$ErrorActionPreference = 'Stop'", "$ErrorActionPreference = 'Stop'"),
        ("$PSNativeCommandUseErrorActionPreference = $true", "$PSNativeCommandUseErrorActionPreference = $true"),
        ("$PSNativeCommandArgumentPassing = 'Standard'", "$PSNativeCommandArgumentPassing = 'Standard'"),
        ("$ProgressPreference = 'SilentlyContinue'", "$ProgressPreference = 'SilentlyContinue'"),
    ];

    /// <summary>
    /// The descriptions of the required header lines a script lacks: the very first line is exactly the shebang; a
    /// <c>#Requires -Version 7.4</c> line within the first five lines; the remaining lines present anywhere. The rules
    /// live in one list (<see cref="RequiredHeaderLines" />); the two position-bound rules are recognised by their
    /// line text.
    /// </summary>
    private static string[] MissingHeaderLines(string[] lines)
    {
        var firstFive = lines.Take(5).ToArray();

        return RequiredHeaderLines
            .Where(rule => rule.Line switch
            {
                "#!/usr/bin/env pwsh" => lines.Length == 0 || lines[0] != rule.Line,
                "#Requires -Version 7.4" => firstFive.All(l => l != rule.Line),
                _ => lines.All(l => !l.Contains(rule.Line, StringComparison.Ordinal)),
            })
            .Select(rule => rule.Description)
            .ToArray();
    }

    /// <summary>
    /// Every <c>*.ps1</c> directly under <c>&lt;repo&gt;/scripts/</c> carries every required header line: a missing
    /// one is named by file and by the line it lacks, and at least one script must be found so the guard is not
    /// reading nothing.
    /// </summary>
    [Fact]
    public void EveryScriptDirectlyUnderScriptsCarriesTheRequiredHeaderLines()
    {
        var scriptsRoot = Path.Combine(RepoRoot(), "scripts");
        var offenders = new List<string>();
        var found = 0;

        foreach (var path in Directory.EnumerateFiles(scriptsRoot, "*.ps1").OrderBy(p => p, StringComparer.Ordinal))
        {
            found++;
            var lines = File.ReadAllLines(path);
            var missing = MissingHeaderLines(lines);

            if (missing.Length > 0)
            {
                offenders.Add($"{Path.GetFileName(path)} lacks: {string.Join("; ", missing)}");
            }
        }

        Assert.True(found >= 1, $"no *.ps1 was found directly under {scriptsRoot}: the guard is checking nothing");
        Assert.Empty(offenders);
    }

    /// <summary>
    /// The helper reads what it claims to read: for each required line, the lines of <c>scripts/Write-BuildFacts.ps1</c>
    /// with that line removed report it missing. The shebang and <c>#Requires</c> are position-bound, so the removal
    /// takes the line in its required place; a contained line can be written more than once (the script toggles
    /// <c>$PSNativeCommandUseErrorActionPreference</c> around a git call), so every matching copy goes.
    /// </summary>
    [Theory]
    [InlineData("#!/usr/bin/env pwsh")]
    [InlineData("#Requires -Version 7.4")]
    [InlineData("Set-StrictMode -Version Latest")]
    [InlineData("$ErrorActionPreference = 'Stop'")]
    [InlineData("$PSNativeCommandUseErrorActionPreference = $true")]
    [InlineData("$PSNativeCommandArgumentPassing = 'Standard'")]
    [InlineData("$ProgressPreference = 'SilentlyContinue'")]
    public void RemovingARequiredLineFromTheSampleScriptIsReportedMissing(string line)
    {
        var lines = File.ReadAllLines(Path.Combine(RepoRoot(), "scripts", "Write-BuildFacts.ps1"));

        var without = line switch
        {
            "#!/usr/bin/env pwsh" => lines.Length > 0 && lines[0] == line
                ? lines.Skip(1).ToArray()
                : lines,
            "#Requires -Version 7.4" => RemoveEveryCopyInFirstFive(lines, line),
            _ => lines.Where(l => !l.Contains(line, StringComparison.Ordinal)).ToArray(),
        };

        Assert.Contains(RequiredHeaderLines.Single(r => r.Line == line).Description, MissingHeaderLines(without));
    }

    /// <summary>Every one of the first five lines that equals <paramref name="line" /> is removed; the rest are
    /// left in place.</summary>
    private static string[] RemoveEveryCopyInFirstFive(string[] lines, string line)
    {
        var firstFive = lines.Take(5).ToArray();

        return lines.Where((l, i) => i >= 5 || firstFive[i] != line).ToArray();
    }

    /// <summary>The repository root: walk up from the test's own bin to the directory that holds the solution, the
    /// route <see cref="SummaryLevelDocumentationGuardTests" /> walks.</summary>
    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Dashboard.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }
}
