namespace Dashboard.Tests;

/// <summary>
/// The word a manifest uses for the name of the environment it describes (#3062): named once on
/// <see cref="JsonRead.EnvironmentWord" />, the shared owner beside <c>GeneratedWord</c> and <c>TruncatedWord</c>, and
/// read by both manifest parsers - the runtime manifest (<c>RuntimeManifestParser</c>) and the database manifest
/// (<c>DatabaseParser</c>) - so a rename of the file's contract moves every read and every refusal with it.
/// <para>
/// The const is internal and the app declares <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>, so its text is
/// read directly; the agreement of the two parsers is pinned through their <c>ParseManifest</c> methods, which refuse
/// a manifest without the word with the one refusal <see cref="FileProblems.MissingOrEmpty"/> builds from it.
/// </para>
/// </summary>
public class ManifestEnvironmentWordTests
{
    /// <summary>The shared owner is the text the file's contract states, and not a different spelling.</summary>
    [Fact]
    public void TheEnvironmentWordIsTheWordTheManifestsWrite()
    {
        Assert.Equal("environment", JsonRead.EnvironmentWord);
    }

    /// <summary>A runtime manifest without <c>environment</c> is refused with exactly the refusal built from the shared word.</summary>
    [Theory]
    [InlineData("""{ "nodes": [] }""")]
    [InlineData("""{ "environment": null, "nodes": [] }""")]
    [InlineData("""{ "environment": "" }""")]
    [InlineData("""{ "environment": "   " }""")]
    public void ARuntimeManifestWithoutTheWordIsRefusedWithTheRefusalBuiltFromTheSharedWord(string json)
    {
        var result = RuntimeManifestParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Equal([FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord)], result.Errors);
    }

    /// <summary>A database manifest without <c>environment</c> is refused with the same refusal built from the shared word.</summary>
    [Theory]
    [InlineData("""{ "database": "db" }""")]
    [InlineData("""{ "environment": null, "database": "db" }""")]
    [InlineData("""{ "environment": "", "database": "db" }""")]
    [InlineData("""{ "environment": "   ", "database": "db" }""")]
    public void ADatabaseManifestWithoutTheWordIsRefusedWithTheRefusalBuiltFromTheSharedWord(string json)
    {
        var result = DatabaseParser.ParseManifest(json);

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.MissingOrEmpty(JsonRead.EnvironmentWord), result.Errors);
    }

    /// <summary>Both parsers still read a manifest whose <c>environment</c> is present and non-blank.</summary>
    [Fact]
    public void BothManifestParsersReadTheEnvironmentUnderTheSharedWord()
    {
        var runtime = RuntimeManifestParser.ParseManifest("""{ "environment": "tdd", "nodes": [] }""");

        Assert.True(runtime.IsValid);
        Assert.Empty(runtime.Errors);
        Assert.Equal("tdd", runtime.Value!.Environment);

        var database = DatabaseParser.ParseManifest("""{ "environment": "tdd", "database": "db", "tables": [] }""");

        Assert.True(database.IsValid);
        Assert.Empty(database.Errors);
        Assert.Equal("tdd", database.Value!.Environment);
    }
}
