namespace Dashboard.Tests;

/// <summary>
/// Guards on the Cobertura merge in <c>scripts/Write-BuildFacts.ps1</c>: the keys must be the <c>LineKey</c> and
/// <c>MethodKey</c> value objects, never '|'-joined strings, because a class name that contains '|' collides with
/// a different file/class pair whose parts join to the same string; and the merge must fold repeated keys through
/// <c>Merge-DictionaryValue</c> with the per-key max policy, never a direct last-wins index assignment.
/// </summary>
public class CoberturaKeyRegressionTests
{
    /// <summary>
    /// The full text of <c>scripts/Write-BuildFacts.ps1</c>.
    /// </summary>
    private static string BuildFactsScriptText => TestPaths.ScriptText("Write-BuildFacts.ps1");

    /// <summary>
    /// The script no longer builds pipe-delimited string keys in <c>Merge-CoberturaClass</c>: a leftover
    /// <c>$classKey|</c> literal is the collision-prone pattern this guard exists to remove.
    /// </summary>
    [Fact]
    public void ScriptDoesNotUsePipeDelimitedStringKeysForCoberturaEntries()
    {
        var text = BuildFactsScriptText;

        Assert.DoesNotContain("$classKey|", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The methods loop in <c>Merge-CoberturaMethods</c> no longer assigns the <c>Complexity</c> dictionary by
    /// direct index (the last-wins pattern); it must go through <c>$Totals.AddComplexity</c>, which applies the
    /// per-key max policy internally, so a method present in more than one Cobertura report keeps the maximum
    /// complexity.
    /// </summary>
    [Fact]
    public void MethodsLoopDoesNotAssignComplexityByDirectIndex()
    {
        var text = BuildFactsScriptText;

        // The call site must use the typed AddComplexity method, never a bare index assignment on $Totals.Complexity.
        Assert.Contains("$Totals.AddComplexity(", text, StringComparison.Ordinal);
        // A bare $Totals.Complexity[key] = in the methods loop (outside the class body) would be last-wins.
        // The class method AddComplexity does index-assign inside its TryGetValue guard, but the call site
        // in Merge-CoberturaMethods must not.
        var methodsFunction = ExtractFunctionBody(text, "Merge-CoberturaMethods");
        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"\$Totals\.Complexity\s*\["), methodsFunction);
    }

    /// <summary>
    /// Guard against the last-wins complexity merge: the loop in <c>Merge-CoberturaMethods</c> must not write
    /// <c>$Totals.Complexity</c> via a bare index assignment; it must call <c>$Totals.AddComplexity</c> so
    /// repeated method keys fold by per-key max instead of last-wins. The old <c>Merge-DictionaryValue</c>
    /// call is gone.
    /// </summary>
    [Fact]
    public void ComplexityMergeUsesAddComplexityNotBareIndexAssignment()
    {
        var text = BuildFactsScriptText;

        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"^\s*\$Totals\.Complexity\[\["), text);
        Assert.Contains("$Totals.AddComplexity(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Merge-DictionaryValue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The merge keys are the <c>LineKey</c> and <c>MethodKey</c> value objects derived from the shared
    /// <c>ValueObjectBase</c>; the old single <c>StringKey</c> class is gone.
    /// </summary>
    [Fact]
    public void ScriptDefinesLineKeyAndMethodKeyNotStringKey()
    {
        var text = BuildFactsScriptText;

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
        var text = BuildFactsScriptText;

        Assert.Contains("class ValueObjectBase", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The <c>LineKey</c> class inherits <c>ValueObjectBase</c> rather than standing alone.
    /// </summary>
    [Fact]
    public void LineKeyInheritsValueObjectBase()
    {
        var text = BuildFactsScriptText;

        Assert.Matches(new System.Text.RegularExpressions.Regex(@"class LineKey\s*:\s*ValueObjectBase"), text);
    }

    /// <summary>
    /// The <c>MethodKey</c> class inherits <c>ValueObjectBase</c> rather than standing alone.
    /// </summary>
    [Fact]
    public void MethodKeyInheritsValueObjectBase()
    {
        var text = BuildFactsScriptText;

        Assert.Matches(new System.Text.RegularExpressions.Regex(@"class MethodKey\s*:\s*ValueObjectBase"), text);
    }

    /// <summary>
    /// The <c>LineKey</c> class body defines only its constructor: it carries no <c>Equals</c> or
    /// <c>GetHashCode</c> of its own; both come from <c>ValueObjectBase</c>.
    /// </summary>
    [Fact]
    public void LineKeyDoesNotDefineItsOwnEqualsOrGetHashCode()
    {
        var text = BuildFactsScriptText;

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
        var text = BuildFactsScriptText;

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
        var text = BuildFactsScriptText;

        var body = ClassBody(text, "ValueObjectBase");
        Assert.Contains("[StringComparison]::Ordinal", body, StringComparison.Ordinal);
        Assert.Contains("[System.HashCode]", body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The body of one top-level <c>function</c> of the script: from the line that starts with
    /// <c>function </c><paramref name="functionName"/>, to the next line that starts, at column 0, with
    /// <c>function </c>, <c>class </c>, or a top-level statement, or to the end of the file.
    /// </summary>
    private static string ExtractFunctionBody(string text, string functionName)
    {
        var lines = text.Split('\n');
        var start = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].StartsWith($"function {functionName}", StringComparison.Ordinal)) { start = i; break; }
        }
        Assert.True(start >= 0, $"the script does not define function {functionName}");

        var end = lines.Length;
        for (var i = start + 1; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("function ", StringComparison.Ordinal) || lines[i].StartsWith("class ", StringComparison.Ordinal))
            {
                end = i;
                break;
            }
        }
        return string.Join('\n', lines[start..end]);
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
            if (!lines[i].StartsWith($"class {className}", StringComparison.Ordinal)) continue;
            start = i;
            break;
        }
        Assert.True(start >= 0, $"the script does not define class {className}");

        var end = -1;
        for (var i = start + 1; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith("class ", StringComparison.Ordinal)) continue;
            end = i;
            break;
        }
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }
}
