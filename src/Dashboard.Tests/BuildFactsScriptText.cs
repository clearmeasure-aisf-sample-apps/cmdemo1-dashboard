namespace Dashboard.Tests;

/// <summary>
/// The text of <c>scripts/Write-BuildFacts.ps1</c> and the one scan that cuts a top-level PowerShell block out of it,
/// shared by the Write-BuildFacts guard tests.
/// </summary>
internal static class BuildFactsScriptText
{
    /// <summary>The PowerShell keyword that opens a top-level function block.</summary>
    internal const string Function = "function";

    /// <summary>The PowerShell keyword that opens a top-level class block.</summary>
    internal const string Class = "class";

    /// <summary>The full text of <c>scripts/Write-BuildFacts.ps1</c>.</summary>
    internal static string Text => TestPaths.ScriptText("Write-BuildFacts.ps1");

    /// <summary>
    /// The body of one top-level <paramref name="kind"/> block (<see cref="Function"/> or <see cref="Class"/>) of
    /// <paramref name="text"/>: from the line that starts, at column 0, with <c>kind name</c>, to the next line that
    /// starts, at column 0, with <c>class </c> or <c>kind </c>, or to the end of the text. Asserts the block exists.
    /// </summary>
    internal static string Block(string text, string kind, string name)
    {
        var lines = text.Split('\n');
        var start = Array.FindIndex(lines, line => line.StartsWith($"{kind} {name}", StringComparison.Ordinal));
        Assert.True(start >= 0, $"the script does not define {kind} {name}");

        var end = Array.FindIndex(lines, start + 1, line => OpensBlock(line, kind));
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }

    /// <summary>True when <paramref name="line"/> opens, at column 0, a class block or another <paramref name="kind"/> block.</summary>
    private static bool OpensBlock(string line, string kind) =>
        line.StartsWith($"{Class} ", StringComparison.Ordinal) || line.StartsWith($"{kind} ", StringComparison.Ordinal);
}
