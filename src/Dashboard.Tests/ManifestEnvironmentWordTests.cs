namespace Dashboard.Tests;

/// <summary>
/// The manifest's required <c>environment</c> word now has one owner, <see cref="JsonRead.EnvironmentWord"/>, that both
/// <see cref="RuntimeManifestParser"/> and <see cref="DatabaseParser"/> read (#3062). These tests pin the value of the
/// owner const, and that each parser's refusal for a missing or empty <c>environment</c> is exactly
/// <see cref="FileProblems.MissingOrEmpty"/> of that word - not a retyped sentence.
/// </summary>
public class ManifestEnvironmentWordTests
{
    /// <summary>The owner const carries the text the file contract states.</summary>
    [Fact]
    public void EnvironmentWordIsTheTextTheManifestContractStates()
    {
        Assert.Equal("environment", JsonRead.EnvironmentWord);
    }

    /// <summary>
    /// A runtime manifest without <c>environment</c> fails with exactly the refusal that names
    /// <see cref="JsonRead.EnvironmentWord"/>.
    /// </summary>
    [Theory]
    [InlineData("""{ "nodes": [] }""")]
    [InlineData("""{ "environment": null }""")]
    [InlineData("""{ "environment": "" }""")]
    [InlineData("""{ "environment": "   " }""")]
    public void ARuntimeManifestWithoutEnvironmentFailsWithTheRefusalThatNamesTheOwnerWord(string json)
    {
        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord), result.Errors);
    }

    /// <summary>
    /// A database manifest without <c>environment</c> fails with exactly the refusal that names
    /// <see cref="JsonRead.EnvironmentWord"/>.
    /// </summary>
    [Theory]
    [InlineData("""{ "database": "db", "tables": [] }""")]
    [InlineData("""{ "environment": null, "database": "db", "tables": [] }""")]
    [InlineData("""{ "environment": "", "database": "db", "tables": [] }""")]
    [InlineData("""{ "environment": "   ", "database": "db", "tables": [] }""")]
    public void ADatabaseManifestWithoutEnvironmentFailsWithTheRefusalThatNamesTheOwnerWord(string json)
    {
        var result = DatabaseParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord), result.Errors);
    }

    /// <summary>
    /// Both parsers still read a manifest whose <c>environment</c> is present and non-blank.
    /// </summary>
    [Fact]
    public void ARuntimeManifestWithEnvironmentIsRead()
    {
        var result = RuntimeManifestParser.ParseManifest("""{ "environment": "uat", "nodes": [] }""");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal("uat", result.Value!.Environment);
    }

    [Fact]
    public void ADatabaseManifestWithEnvironmentIsRead()
    {
        var result = DatabaseParser.ParseManifest("""{ "environment": "prod", "database": "db", "tables": [] }""");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal("prod", result.Value!.Environment);
    }
}
