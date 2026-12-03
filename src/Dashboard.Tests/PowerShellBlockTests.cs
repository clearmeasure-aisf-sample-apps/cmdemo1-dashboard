using Xunit.Sdk;

namespace Dashboard.Tests;

/// <summary>
/// Pins how <see cref="PowerShellBlock"/> cuts one top-level block out of a script: where it starts, which
/// column-0 keywords end it for each kind, and the message it fails with when the block is missing.
/// </summary>
public class PowerShellBlockTests
{
    private const string Script =
        "Set-StrictMode -Version Latest\n" +
        "class First {\n" +
        "  [string]$A\n" +
        "}\n" +
        "function Get-One {\n" +
        "  return 1\n" +
        "}\n" +
        "class Second {\n" +
        "  [int]$B\n" +
        "}\n" +
        "function Get-Two {\n" +
        "  return 2\n" +
        "}";

    /// <summary>A function block ends at the next column-0 <c>class </c> line.</summary>
    [Fact]
    public void FunctionEndsAtTheNextClass()
    {
        Assert.Equal("function Get-One {\n  return 1\n}", PowerShellBlock.Function(Script, "Get-One"));
    }

    /// <summary>The last function block runs to the end of the text.</summary>
    [Fact]
    public void LastFunctionRunsToTheEndOfTheText()
    {
        Assert.Equal("function Get-Two {\n  return 2\n}", PowerShellBlock.Function(Script, "Get-Two"));
    }

    /// <summary>A class block runs past a <c>function </c> line and ends only at the next <c>class </c> line.</summary>
    [Fact]
    public void ClassEndsOnlyAtTheNextClass()
    {
        Assert.Equal("class First {\n  [string]$A\n}\nfunction Get-One {\n  return 1\n}", PowerShellBlock.Class(Script, "First"));
    }

    /// <summary>A missing block fails with a message that names its kind and name.</summary>
    [Theory]
    [InlineData("function", "Get-Three")]
    [InlineData("class", "Third")]
    public void MissingBlockFailsNamingItsKindAndName(string kind, string name)
    {
        var failure = Assert.Throws<TrueException>(() =>
            kind == "function" ? PowerShellBlock.Function(Script, name) : PowerShellBlock.Class(Script, name));

        Assert.Contains($"the script does not define {kind} {name}", failure.Message, StringComparison.Ordinal);
    }
}
