namespace Dashboard.Tests;

/// <summary>
/// Reads one top-level block of a PowerShell script, said once for every guard test that inspects a
/// <c>function</c> or a <c>class</c> of <c>scripts/Write-BuildFacts.ps1</c>.
/// </summary>
internal static class PowerShellBlocks
{
    /// <summary>The keyword that opens a top-level PowerShell function.</summary>
    internal const string Function = "function";

    /// <summary>The keyword that opens a top-level PowerShell class.</summary>
    internal const string Class = "class";

    /// <summary>
    /// The body of one top-level block of <paramref name="text"/>: from the line that starts, at column 0, with
    /// <paramref name="kind"/>, a space and <paramref name="name"/>, to the next line that starts, at column 0, with
    /// <paramref name="kind"/> and a space or with <c>class </c>, or to the end of the text. A <c>function</c> block
    /// therefore ends at the next function or class; a <c>class</c> block only at the next class. Asserts that the
    /// block exists.
    /// </summary>
    internal static string Block(string text, string kind, string name)
    {
        var lines = text.Split('\n');
        var start = Array.FindIndex(lines, line => line.StartsWith($"{kind} {name}", StringComparison.Ordinal));
        Assert.True(start >= 0, $"the script does not define {kind} {name}");

        var end = Array.FindIndex(lines, start + 1, line => StartsBlock(line, kind));
        return string.Join('\n', lines[start..(end < 0 ? lines.Length : end)]);
    }

    /// <summary>Whether <paramref name="line"/> opens, at column 0, a block that ends a <paramref name="kind"/> block.</summary>
    private static bool StartsBlock(string line, string kind) =>
        line.StartsWith($"{kind} ", StringComparison.Ordinal) || line.StartsWith($"{Class} ", StringComparison.Ordinal);
}
