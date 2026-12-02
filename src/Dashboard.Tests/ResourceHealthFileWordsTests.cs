namespace Dashboard.Tests;

/// <summary>
/// The <c>containers.json</c> field names <see cref="ResourceHealthReport.Parse"/> and <c>ResourceHealthReading.Read</c>
/// read are named once each, as private consts beside the words they read: <c>resources</c>, <c>id</c>,
/// <c>health</c>, <c>status</c>, <c>checkedAt</c>, <c>source</c> and <c>summary</c>. The file is composed by the
/// <see cref="Containers"/> object mother, so the read is pinned against the pipeline's shape, not against itself.
/// </summary>
public class ResourceHealthFileWordsTests
{
    private static readonly DateTimeOffset CheckedAt = Containers.Read.AddMinutes(-5);

    /// <summary>A reading under <c>resources.&lt;group&gt;[].health</c> arrives with every field it carries.</summary>
    [Fact]
    public void EveryFieldOfAHealthSectionArrivesOnTheReading()
    {
        var report = Containers.Report(Containers.Reading.Of(
            Containers.KeyVault, "Degraded", ResourceHealthReading.FromProvisioningState, CheckedAt, "Partly down"));

        var reading = report.Find(Containers.KeyVault);

        Assert.NotNull(reading);
        Assert.Equal("degraded", reading.Status);
        Assert.Equal(ResourceHealthReading.FromProvisioningState, reading.Source);
        Assert.Equal(CheckedAt, reading.CheckedAt);
        Assert.Equal("Partly down", reading.Summary);
        Assert.Equal(Containers.Read, report.Generated);
    }

    /// <summary>A record without its <c>id</c> is skipped; its neighbour is still read.</summary>
    [Fact]
    public void ARecordWithoutAnIdIsSkipped()
    {
        var report = ResourceHealthReport.Parse(
            """
            { "resources": { "nonprod": [
              { "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T21:37:00Z" } },
              { "id": "kv", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T21:37:00Z" } }
            ] } }
            """);

        Assert.NotNull(report);
        Assert.Equal(["kv"], report.Readings.Keys);
    }

    /// <summary>A record without its <c>health</c> is skipped; its neighbour is still read.</summary>
    [Fact]
    public void ARecordWithoutHealthIsSkipped()
    {
        var report = ResourceHealthReport.Parse(
            """
            { "resources": { "nonprod": [
              { "id": "bare" },
              { "id": "kv", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-04T21:37:00Z" } }
            ] } }
            """);

        Assert.NotNull(report);
        Assert.Equal(["kv"], report.Readings.Keys);
        Assert.Null(report.Find("bare"));
    }

    /// <summary>Each field name is typed exactly once in <c>ResourceHealth.cs</c>: in its const, not in a read.</summary>
    [Theory]
    [InlineData("resources")]
    [InlineData("id")]
    [InlineData("health")]
    [InlineData("status")]
    [InlineData("checkedAt")]
    [InlineData("source")]
    [InlineData("summary")]
    public void EachFieldNameIsTypedOnceInTheReader(string field)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));
        var literal = $"\"{field}\"";

        var count = source.Split(literal).Length - 1;

        Assert.Equal(1, count);
        Assert.Contains($"Word = {literal};", source, StringComparison.Ordinal);
    }
}
