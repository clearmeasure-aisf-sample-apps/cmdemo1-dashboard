using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// Guards on the Cobertura merge in <c>scripts/Write-BuildFacts.ps1</c>: the keys must be the <c>LineKey</c> and
/// <c>MethodKey</c> value objects, never '|'-joined strings, because a class name that contains '|' collides with
/// a different file/class pair whose parts join to the same string.
/// </summary>
public class CoberturaKeyRegressionTests
{
    /// <summary>
    /// The script no longer builds pipe-delimited string keys in <c>Merge-CoberturaClass</c>: a leftover
    /// <c>$classKey|</c> literal is the collision-prone pattern this guard exists to remove.
    /// </summary>
    [Fact]
    public void ScriptDoesNotUsePipeDelimitedStringKeysForCoberturaEntries()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.DoesNotContain("$classKey|", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The methods loop in <c>Merge-CoberturaClass</c> no longer assigns the <c>Complexity</c> dictionary by
    /// direct index (the last-wins pattern); it must go through <c>Merge-DictionaryValue</c> with the per-key max
    /// policy, so a method present in more than one Cobertura report keeps the maximum complexity.
    /// </summary>
    [Fact]
    public void MethodsLoopDoesNotAssignComplexityByDirectIndex()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.DoesNotMatch(new Regex(@"Complexity\s*\[[^\]]*\]\s*=", RegexOptions.Singleline), text);
    }

    /// <summary>
    /// The merge keys are the <c>LineKey</c> and <c>MethodKey</c> value objects derived from the shared
    /// <c>ValueObjectBase</c>; the old single <c>StringKey</c> class is gone.
    /// </summary>
    [Fact]
    public void ScriptDefinesLineKeyAndMethodKeyNotStringKey()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Contains("class LineKey", text, StringComparison.Ordinal);
        Assert.Contains("class MethodKey", text, StringComparison.Ordinal);
        Assert.DoesNotContain("class StringKey", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The script defines the shared <c>ValueObjectBase</c> class that the merge keys inherit.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheValueObjectBaseClass()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Contains("class ValueObjectBase", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>LineKey</c> and <c>MethodKey</c> classes inherit <c>ValueObjectBase</c> rather than standing alone.
    /// </summary>
    [Theory]
    [InlineData("LineKey")]
    [InlineData("MethodKey")]
    public void KeyInheritsValueObjectBase(string className)
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Matches(new Regex(@$"class {className}\s*:\s*ValueObjectBase"), text);
    }

    /// <summary>
    /// The <c>LineKey</c> and <c>MethodKey</c> class bodies define only their constructors: they carry no
    /// <c>Equals</c> or <c>GetHashCode</c> of their own; both come from <c>ValueObjectBase</c>.
    /// </summary>
    [Theory]
    [InlineData("LineKey")]
    [InlineData("MethodKey")]
    public void KeyDoesNotDefineItsOwnEqualsOrGetHashCode(string className)
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        var body = ClassBody(text, className);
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
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        var body = ClassBody(text, "ValueObjectBase");
        Assert.Contains("[StringComparison]::Ordinal", body, StringComparison.Ordinal);
        Assert.Contains("[System.HashCode]", body, StringComparison.Ordinal);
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
