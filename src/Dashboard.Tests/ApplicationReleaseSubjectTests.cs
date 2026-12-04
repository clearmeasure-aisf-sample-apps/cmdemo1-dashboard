namespace Dashboard.Tests;

/// <summary>
/// The five sentences of <see cref="ApplicationText" /> that name one release's architecture diagram by its subject
/// <c>ui 1.0.42</c>, pinned word for word so the subject they share keeps one shape in all of them.
/// </summary>
public class ApplicationReleaseSubjectTests
{
    private const string Deployable = "ui";
    private const string Version = "1.0.42";

    private static ApplicationArchitecture Architecture(int assemblies) =>
        new(null, null, null, [.. Enumerable.Range(0, assemblies).Select(number => new ApplicationAssembly($"A{number}", Entry: false, [], []))], false);

    [Fact]
    public void TheAltTextOfNoAssembliesNamesTheRelease()
    {
        Assert.Equal("Architecture of ui 1.0.42: no assemblies", ApplicationText.AltText(Deployable, Version, Architecture(0)));
    }

    [Fact]
    public void TheAltTextOfThreeAssembliesNamesTheRelease()
    {
        Assert.Equal("Assemblies of ui 1.0.42: 3 assemblies", ApplicationText.AltText(Deployable, Version, Architecture(3)));
    }

    [Fact]
    public void TheMissingLineNamesTheRelease()
    {
        Assert.Equal(
            "No architecture diagram of ui 1.0.42 yet: its repository publishes one with each release.",
            ApplicationText.ProblemLine(Deployable, Version, ApplicationReadState.Missing));
    }

    [Fact]
    public void TheFailedLineNamesTheRelease()
    {
        Assert.Equal(
            "The architecture diagram of ui 1.0.42 could not be read.",
            ApplicationText.ProblemLine(Deployable, Version, ApplicationReadState.Failed));
    }

    [Fact]
    public void TheDiagramLinkTitleNamesTheRelease()
    {
        var link = ApplicationText.DiagramLink(new Uri("https://example.test/ui/1.0.42.svg"), Deployable, Version);

        Assert.Equal("The diagram of ui 1.0.42 as its repository published it (opens in a new tab)", link.Title);
    }
}
