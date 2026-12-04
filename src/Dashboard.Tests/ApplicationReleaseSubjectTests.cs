namespace Dashboard.Tests;

/// <summary>
/// The release a diagram is of, <c>ui 1.0.42</c>, is said the same way in every sentence of
/// <see cref="ApplicationText" /> that names it: both arms of the alternative text, both problem lines and the title
/// of the full-size link.
/// </summary>
public sealed class ApplicationReleaseSubjectTests
{
    private static ApplicationArchitecture Architecture(int assemblies) =>
        new(null, null, null, [.. Enumerable.Range(0, assemblies).Select(number => new ApplicationAssembly($"A{number}", Entry: false, [], []))], false);

    [Fact]
    public void AltTextWithNoAssembliesNamesTheRelease() =>
        Assert.Equal("Architecture of ui 1.0.42: no assemblies", ApplicationText.AltText("ui", "1.0.42", Architecture(0)));

    [Fact]
    public void AltTextWithAssembliesNamesTheRelease() =>
        Assert.Equal("Assemblies of ui 1.0.42: 3 assemblies", ApplicationText.AltText("ui", "1.0.42", Architecture(3)));

    [Fact]
    public void MissingLineNamesTheRelease() =>
        Assert.Equal(
            "No architecture diagram of ui 1.0.42 yet: its repository publishes one with each release.",
            ApplicationText.ProblemLine("ui", "1.0.42", ApplicationReadState.Missing));

    [Fact]
    public void FailedLineNamesTheRelease() =>
        Assert.Equal(
            "The architecture diagram of ui 1.0.42 could not be read.",
            ApplicationText.ProblemLine("ui", "1.0.42", ApplicationReadState.Failed));

    [Fact]
    public void DiagramLinkTitleNamesTheRelease() =>
        Assert.Equal(
            "The diagram of ui 1.0.42 as its repository published it (opens in a new tab)",
            ApplicationText.DiagramLink(new Uri("https://example.test/ui/1.0.42.svg"), "ui", "1.0.42").Title);
}
