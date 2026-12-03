using Xunit.Sdk;

namespace Dashboard.Tests;

/// <summary>
/// Pins <see cref="PowerShellBlocks.Block"/>: where a <c>function</c> and a <c>class</c> block start and end, and the
/// message it fails with when the script does not define the block.
/// </summary>
public class PowerShellBlocksTests
{
    private const string Script =
        "Set-StrictMode -Version Latest\n" +
        "class First {\n" +
        "}\n" +
        "function Alpha {\n" +
        "    'alpha'\n" +
        "}\n" +
        "function Beta {\n" +
        "}\n" +
        "class Second {\n" +
        "    function Indented { }\n" +
        "}";

    /// <summary>A function block runs from its own line to the next top-level function.</summary>
    [Fact]
    public void FunctionBlockEndsAtTheNextFunction()
    {
        Assert.Equal("function Alpha {\n    'alpha'\n}", PowerShellBlocks.Block(Script, PowerShellBlocks.Function, "Alpha"));
    }

    /// <summary>A function block also ends at the next top-level class.</summary>
    [Fact]
    public void FunctionBlockEndsAtTheNextClass()
    {
        Assert.Equal("function Beta {\n}", PowerShellBlocks.Block(Script, PowerShellBlocks.Function, "Beta"));
    }

    /// <summary>A class block runs through the functions after it, up to the next top-level class.</summary>
    [Fact]
    public void ClassBlockEndsOnlyAtTheNextClass()
    {
        var body = PowerShellBlocks.Block(Script, PowerShellBlocks.Class, "First");

        Assert.StartsWith("class First {", body, StringComparison.Ordinal);
        Assert.Contains("function Beta {", body, StringComparison.Ordinal);
        Assert.DoesNotContain("class Second", body, StringComparison.Ordinal);
    }

    /// <summary>The last class block runs to the end of the text, and an indented keyword does not end it.</summary>
    [Fact]
    public void LastClassBlockRunsToTheEndOfTheText()
    {
        Assert.Equal("class Second {\n    function Indented { }\n}", PowerShellBlocks.Block(Script, PowerShellBlocks.Class, "Second"));
    }

    /// <summary>A block the script does not define fails with the message that names its kind and name.</summary>
    [Theory]
    [InlineData(PowerShellBlocks.Function, "Missing", "the script does not define function Missing")]
    [InlineData(PowerShellBlocks.Class, "Missing", "the script does not define class Missing")]
    [InlineData(PowerShellBlocks.Class, "Indented", "the script does not define class Indented")]
    public void MissingBlockFailsNamingItsKindAndName(string kind, string name, string message)
    {
        var failure = Assert.Throws<TrueException>(() => PowerShellBlocks.Block(Script, kind, name));

        Assert.StartsWith(message, failure.Message, StringComparison.Ordinal);
    }
}
