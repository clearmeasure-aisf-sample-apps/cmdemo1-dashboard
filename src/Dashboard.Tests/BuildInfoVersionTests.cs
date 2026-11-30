using System.Text.Json;

namespace Dashboard.Tests;

/// <summary>
/// Pins that <see cref="BuildInfo.Parse" /> reads the version through <see cref="VersionText.Read" />:
/// the same display rule (cut at <c>+</c>, null when blank) as every other reader of a versioned object.
/// </summary>
public class BuildInfoVersionTests
{
    [Theory]
    [InlineData("""{"version":"1.0.57+abc","commit":"c0ffee"}""", "1.0.57")]
    [InlineData("""{"version":"   ","commit":"c0ffee"}""", null)]
    [InlineData("""{"version":"+only","commit":"c0ffee"}""", null)]
    public void TheVersionIsReadThroughVersionText(string json, string? expected)
    {
        var build = BuildInfo.Parse(json)!;

        Assert.Equal(expected, build.Version);
        Assert.Equal("c0ffee", build.Commit);
    }

    [Theory]
    [InlineData("""{"version":"1.0.57+abc","commit":"c0ffee"}""")]
    [InlineData("""{"version":"   ","commit":"c0ffee"}""")]
    [InlineData("""{"version":"+only","commit":"c0ffee"}""")]
    public void TheParseMatchesVersionTextReadDirectly(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement.Clone();

        Assert.Equal(VersionText.Read(root), BuildInfo.Parse(json)!.Version);
    }
}
