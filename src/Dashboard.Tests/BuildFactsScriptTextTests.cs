using Xunit.Sdk;

namespace Dashboard.Tests;

/// <summary>
/// Pins the block scan the Write-BuildFacts guard tests share: a function block ends at the next column-0 function or
/// class, a class block ends only at the next column-0 class, and a missing block fails with the same message.
/// </summary>
public class BuildFactsScriptTextTests
{
    private const string Script = "function A {\n  a\n}\nfunction B {\n}\nclass C {\n  c\n}\nfunction D {\n}\nclass E {\n}";

    [Fact]
    public void FunctionBlockEndsAtTheNextFunction()
    {
        Assert.Equal("function A {\n  a\n}", BuildFactsScriptText.Block(Script, BuildFactsScriptText.Function, "A"));
    }

    [Fact]
    public void FunctionBlockEndsAtTheNextClass()
    {
        Assert.Equal("function B {\n}", BuildFactsScriptText.Block(Script, BuildFactsScriptText.Function, "B"));
    }

    [Fact]
    public void ClassBlockRunsPastFunctionsToTheNextClass()
    {
        Assert.Equal("class C {\n  c\n}\nfunction D {\n}", BuildFactsScriptText.Block(Script, BuildFactsScriptText.Class, "C"));
    }

    [Fact]
    public void LastBlockRunsToTheEndOfTheText()
    {
        Assert.Equal("class E {\n}", BuildFactsScriptText.Block(Script, BuildFactsScriptText.Class, "E"));
    }

    [Fact]
    public void MissingBlockFailsNamingTheKindAndName()
    {
        var failure = Assert.Throws<TrueException>(() => BuildFactsScriptText.Block(Script, BuildFactsScriptText.Class, "Missing"));
        Assert.StartsWith("the script does not define class Missing", failure.Message, StringComparison.Ordinal);
    }
}
