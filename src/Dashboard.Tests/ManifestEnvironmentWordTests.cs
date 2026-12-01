namespace Dashboard.Tests;

/// <summary>
/// The one owner of the manifest's required root word for the environment it describes,
/// <see cref="JsonRead.EnvironmentWord" /> (#3062): the runtime manifest and the database manifest both read it
/// under it, and both refuse a manifest without it with the refusal that names the word.
/// </summary>
public class ManifestEnvironmentWordTests
{
    /// <summary>The shared owner is the word the manifests write.</summary>
    [Fact]
    public void TheEnvironmentWordIsEnvironment() =>
        Assert.Equal("environment", JsonRead.EnvironmentWord);

    /// <summary>
    /// A runtime manifest without <c>environment</c> (or with a blank one) fails with exactly the refusal that names
    /// the shared word.
    /// </summary>
    [Theory]
    [InlineData("""{ "nodes": [] }""")] // no such name
    [InlineData("""{ "environment": "" }""")] // blank
    [InlineData("""{ "environment": "   " }""")] // blank
    [InlineData("""{ "environment": null }""")] // not a word
    public void ARuntimeManifestWithoutAnEnvironmentFailsWithTheRefusalThatNamesTheSharedWord(string json)
    {
        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord), result.Errors);
    }

    /// <summary>A database manifest without <c>environment</c> (or with a blank one) fails with exactly the refusal that names the shared word.</summary>
    [Theory]
    [InlineData("""{ "database": "demo", "tables": [] }""")] // no such name
    [InlineData("""{ "environment": "", "database": "demo", "tables": [] }""")] // blank
    public void ADatabaseManifestWithoutAnEnvironmentFailsWithTheRefusalThatNamesTheSharedWord(string json)
    {
        var result = DatabaseParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord), result.Errors);
    }

    /// <summary>The runtime parser still reads a manifest whose <c>environment</c> is present and non-blank.</summary>
    [Fact]
    public void TheRuntimeParserStillReadsAPresentEnvironment()
    {
        var result = RuntimeManifestParser.ParseManifest("""{ "environment": "uat" }""");

        Assert.True(result.IsValid);
        Assert.Equal("uat", result.Value!.Environment);
    }

    /// <summary>The database parser still reads a manifest whose <c>environment</c> is present and non-blank.</summary>
    [Fact]
    public void TheDatabaseParserStillReadsAPresentEnvironment()
    {
        var result = DatabaseParser.ParseManifest("""{ "environment": "uat", "database": "demo", "tables": [] }""");

        Assert.True(result.IsValid);
        Assert.Equal("uat", result.Value!.Environment);
    }
}
