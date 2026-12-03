using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The words of <c>containers.json</c> that <see cref="ResourceHealthReport.Parse" /> and
/// <see cref="ResourceHealthReading" />'s read look up are named once each, as private consts beside
/// <see cref="ResourceHealthReading.FromResourceHealth" />, the way <c>DeliveryReport</c> names its file words. The
/// consts are private, so they are pinned by reflection; the read itself is pinned through
/// <see cref="Containers.Report(Containers.Reading[])" />, and a source scan keeps each field name typed exactly once.
/// </summary>
public class ResourceHealthFileWordsTests
{
    private static readonly DateTimeOffset CheckedAt = new(2026, 10, 4, 20, 15, 0, TimeSpan.Zero);

    public static TheoryData<Type, string, string> FileWords => new()
    {
        { typeof(ResourceHealthReport), "ResourcesWord", "resources" },
        { typeof(ResourceHealthReport), "IdWord", "id" },
        { typeof(ResourceHealthReport), "HealthWord", "health" },
        { typeof(ResourceHealthReading), "StatusWord", "status" },
        { typeof(ResourceHealthReading), "CheckedAtWord", "checkedAt" },
        { typeof(ResourceHealthReading), "SourceWord", "source" },
        { typeof(ResourceHealthReading), "SummaryWord", "summary" }
    };

    /// <summary>Each file word is a private compile-time const holding the field name the pipeline writes.</summary>
    [Theory]
    [MemberData(nameof(FileWords))]
    public void EachFileWordIsAPrivateConstOfTheFieldName(Type owner, string name, string word)
    {
        var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{owner.Name}.{name} is a compile-time const.");
        Assert.True(field.IsPrivate, $"{owner.Name}.{name} stays private.");
        Assert.Equal(word, field.GetRawConstantValue());
    }

    /// <summary>
    /// A record under <c>resources.&lt;group&gt;[]</c> with its <c>health</c> filled in arrives whole: the status,
    /// the source, the moment and the summary all reach the <see cref="ResourceHealthReading" />.
    /// </summary>
    [Fact]
    public void EveryFieldOfAHealthSectionArrivesOnTheReading()
    {
        var report = Containers.Report(Containers.Reading.Of(
            Containers.KeyVault, "Degraded", ResourceHealthReading.FromProvisioningState, CheckedAt, "Throttled"));

        var reading = report.Find(Containers.KeyVault);

        Assert.NotNull(reading);
        Assert.Equal("degraded", reading.Status);
        Assert.Equal(ResourceHealthReading.FromProvisioningState, reading.Source);
        Assert.Equal(CheckedAt, reading.CheckedAt);
        Assert.Equal("Throttled", reading.Summary);
        Assert.Equal(Containers.Read, report.Generated);
    }

    /// <summary>A record without an <c>id</c> is skipped; the record beside it is still read.</summary>
    [Fact]
    public void ARecordWithoutAnIdIsSkipped()
    {
        var report = ResourceHealthReport.Parse("""
            { "resources": { "prod": [
              { "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T20:15:00Z" } },
              { "id": "/s/kept", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T20:15:00Z" } }
            ] } }
            """);

        Assert.NotNull(report);
        Assert.Single(report.Readings);
        Assert.NotNull(report.Find("/s/kept"));
    }

    /// <summary>A record without a <c>health</c> section is skipped; the record beside it is still read.</summary>
    [Fact]
    public void ARecordWithoutHealthIsSkipped()
    {
        var report = ResourceHealthReport.Parse("""
            { "resources": { "prod": [
              { "id": "/s/bare" },
              { "id": "/s/kept", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T20:15:00Z" } }
            ] } }
            """);

        Assert.NotNull(report);
        Assert.Null(report.Find("/s/bare"));
        Assert.NotNull(report.Find("/s/kept"));
        Assert.Single(report.Readings);
    }

    /// <summary>A file without <c>resources</c> is not a report.</summary>
    [Fact]
    public void AFileWithoutResourcesIsNotAReport() =>
        Assert.Null(ResourceHealthReport.Parse("""{ "generated": "2026-10-04T21:37:00Z" }"""));

    /// <summary>
    /// <c>ResourceHealth.cs</c> types each field name of <c>containers.json</c> exactly once, quoted: in its const.
    /// </summary>
    [Theory]
    [InlineData("resources")]
    [InlineData("id")]
    [InlineData("health")]
    [InlineData("status")]
    [InlineData("checkedAt")]
    [InlineData("source")]
    [InlineData("summary")]
    public void ResourceHealthTypesEachFieldNameOnce(string word)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));
        var quoted = $"\"{word}\"";

        Assert.Equal(1, Occurrences(source, quoted));
    }

    private static int Occurrences(string text, string part)
    {
        var count = 0;
        for (var at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
