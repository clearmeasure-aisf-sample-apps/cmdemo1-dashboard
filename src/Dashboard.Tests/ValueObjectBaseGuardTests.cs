namespace Dashboard.Tests;

/// <summary>
/// Guards on the <c>ValueObjectBase</c> refactor in <c>scripts/Write-BuildFacts.ps1</c>: the shared base class holds the
/// string parts and decides equality by the part-by-part Ordinal comparison with <c>System.HashCode</c>; the keys of
/// the Cobertura merge are <c>LineKey</c> and <c>MethodKey</c>, each inheriting the base and defining only its
/// constructor, so neither carries its own <c>Equals</c> or <c>GetHashCode</c>; and a Cobertura fixture run through
/// the script still produces the <c>coverage</c> and <c>complexity</c> sections.
/// </summary>
public class ValueObjectBaseGuardTests
{
    /// <summary>
    /// The script defines the shared <c>ValueObjectBase</c> class that the merge keys inherit.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheValueObjectBaseClass()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("class ValueObjectBase", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The line key inherits <c>ValueObjectBase</c> rather than standing alone.
    /// </summary>
    [Fact]
    public void LineKeyInheritsValueObjectBase()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Matches(new System.Text.RegularExpressions.Regex(@"class LineKey\s*:\s*ValueObjectBase"), text);
    }

    /// <summary>
    /// The method key inherits <c>ValueObjectBase</c> rather than standing alone.
    /// </summary>
    [Fact]
    public void MethodKeyInheritsValueObjectBase()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Matches(new System.Text.RegularExpressions.Regex(@"class MethodKey\s*:\s*ValueObjectBase"), text);
    }

    /// <summary>
    /// The <c>LineKey</c> class body defines only its constructor: it carries no <c>Equals</c> or
    /// <c>GetHashCode</c> of its own; both come from <c>ValueObjectBase</c>.
    /// </summary>
    [Fact]
    public void LineKeyDoesNotDefineItsOwnEqualsOrGetHashCode()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        var body = ClassBody(text, "LineKey");
        Assert.DoesNotContain("Equals(", body, StringComparison.Ordinal);
        Assert.DoesNotContain("GetHashCode()", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>MethodKey</c> class body defines only its constructor: it carries no <c>Equals</c> or
    /// <c>GetHashCode</c> of its own; both come from <c>ValueObjectBase</c>.
    /// </summary>
    [Fact]
    public void MethodKeyDoesNotDefineItsOwnEqualsOrGetHashCode()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        var body = ClassBody(text, "MethodKey");
        Assert.DoesNotContain("Equals(", body, StringComparison.Ordinal);
        Assert.DoesNotContain("GetHashCode()", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>ValueObjectBase</c> class body compares parts with <c>[StringComparison]::Ordinal</c> and hashes them
    /// with <c>[System.HashCode]</c>.
    /// </summary>
    [Fact]
    public void ValueObjectBaseUsesOrdinalComparisonAndHashCode()
    {
        var scriptPath = Path.Combine(TestPaths.RepoRoot(), "scripts", "Write-BuildFacts.ps1");
        var text = File.ReadAllText(scriptPath);

        var body = ClassBody(text, "ValueObjectBase");
        Assert.Contains("[StringComparison]::Ordinal", body, StringComparison.Ordinal);
        Assert.Contains("[System.HashCode]", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// With a minimal Cobertura fixture, the script runs and its build-facts output carries the <c>coverage</c>
    /// and <c>complexity</c> sections with non-null values.
    /// </summary>
    [Fact]
    public void ScriptRunsAndProducesCoverageAndComplexitySections()
    {
        var root = TestPaths.RepoRoot();
        var scriptPath = Path.Combine(root, "scripts", "Write-BuildFacts.ps1");

        var resultsDir = Directory.CreateTempSubdirectory("value-object-base-tests-").FullName;
        var outputDir = Directory.CreateTempSubdirectory("value-object-base-output-").FullName;
        var coveragePath = Path.Combine(resultsDir, "fixture.cobertura.xml");
        File.WriteAllText(coveragePath, """
<?xml version="1.0"?>
<report>
  <classes>
    <class filename="src/A.cs" name="A">
      <lines>
        <line number="1" hits="2"/>
        <line number="2" hits="0" condition-coverage="(1/2)"/>
      </lines>
      <methods>
        <method name="Alpha" signature="int" complexity="3"/>
      </methods>
    </class>
    <class filename="src/B.cs" name="B">
      <lines>
        <line number="1" hits="1"/>
      </lines>
      <methods>
        <method name="Beta" signature="void" complexity="1"/>
      </methods>
    </class>
  </classes>
</report>
""");

        var outputPath = Path.Combine(outputDir, "build-facts.json");

        var process = new System.Diagnostics.Process();
        process.StartInfo.FileName = "pwsh";
        process.StartInfo.WorkingDirectory = root;
        process.StartInfo.Arguments =
            $"-NoProfile -File \"{scriptPath}\" -Version 1.0.1 -BuiltAt 2025-01-01T00:00:00Z" +
            $" -TestResultsPath \"{resultsDir}\" -OutputPath \"{outputPath}\"";
        process.Start();
        process.WaitForExit();
        var exitCode = process.ExitCode;
        process.Dispose();
        Assert.Equal(0, exitCode);

        var json = File.ReadAllText(outputPath);
        var document = System.Text.Json.JsonDocument.Parse(json);
        Assert.True(document.RootElement.TryGetProperty("coverage", out var coverageValue));
        Assert.True(document.RootElement.TryGetProperty("complexity", out var complexityValue));
        Assert.NotEqual(System.Text.Json.JsonValueKind.Null, coverageValue!.ValueKind);
        Assert.NotEqual(System.Text.Json.JsonValueKind.Null, complexityValue!.ValueKind);

        try
        {
        }
        finally
        {
            Directory.Delete(resultsDir, recursive: true);
            Directory.Delete(outputDir, recursive: true);
        }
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
