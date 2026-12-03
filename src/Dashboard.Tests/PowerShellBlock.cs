namespace Dashboard.Tests;

/// <summary>
/// Reads one top-level block (a <c>function</c> or a <c>class</c>) out of a PowerShell script's text, for the guard
/// tests that pin what a block of <c>scripts/Write-BuildFacts.ps1</c> may or may not say.
/// </summary>
internal static class PowerShellBlock
{
    /// <summary>
    /// The body of one top-level <c>function</c> of the script: from the line that starts with
    /// <c>function </c><paramref name="name"/>, to the next line that starts, at column 0, with
    /// <c>function </c> or <c>class </c>, or to the end of the file.
    /// </summary>
    internal static string Function(string text, string name) => Block(text, "function", name, "function ", "class ");

    /// <summary>
    /// The body of one top-level <c>class</c> of the script: from the line that starts, at column 0, with
    /// <c>class </c><paramref name="name"/>, to the next such <c>class </c> line, or to the end of the file.
    /// </summary>
    internal static string Class(string text, string name) => Block(text, "class", name, "class ");

    /// <summary>
    /// The lines from the first one that starts with <paramref name="kind"/> <paramref name="name"/> up to (not
    /// including) the next line that starts with one of <paramref name="endKeywords"/>, joined with <c>'\n'</c>;
    /// asserts the block exists.
    /// </summary>
    private static string Block(string text, string kind, string name, params string[] endKeywords)
    {
        var lines = text.Split('\n');
        var start = Array.FindIndex(lines, line => line.StartsWith($"{kind} {name}", StringComparison.Ordinal));
        Assert.True(start >= 0, $"the script does not define {kind} {name}");

        var end = Array.FindIndex(lines, start + 1,
            line => endKeywords.Any(keyword => line.StartsWith(keyword, StringComparison.Ordinal)));
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }
}
