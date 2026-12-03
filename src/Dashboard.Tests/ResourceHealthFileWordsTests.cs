using System.Reflection;
using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// The <c>containers.json</c> words <see cref="ResourceHealthReport.Parse" /> and <see cref="ResourceHealthReading" />'s
/// read look up - <c>resources</c>, <c>id</c>, <c>health</c>, <c>status</c>, <c>checkedAt</c>, <c>source</c> and
/// <c>summary</c> - are named once each as private consts, and the file still reads as before through them.
/// </summary>
public partial class ResourceHealthFileWordsTests
{
    private const string Prod = Containers.IdPrefix + "rg/providers/Microsoft.KeyVault/vaults/prod";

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

    /// <summary>Each file word is a private compile-time const holding the key the file writes.</summary>
    [Theory]
    [MemberData(nameof(FileWords))]
    public void EachFileWordIsAPrivateConstOfItsKey(Type owner, string name, string key)
    {
        var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{owner.Name}.{name} is a compile-time const.");
        Assert.True(field.IsPrivate, $"{owner.Name}.{name} is private.");
        Assert.Equal(key, field.GetValue(null));
    }

    /// <summary>The source types each key, quoted, exactly once: the const that names it.</summary>
    [Theory]
    [MemberData(nameof(FileWords))]
    public void TheSourceTypesEachKeyOnce(Type owner, string name, string key)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));

        Assert.Single(Regex.Matches(source, Regex.Escape($"\"{key}\"")));
        Assert.Contains($"private const string {name} = \"{key}\";", source, StringComparison.Ordinal);
        Assert.Contains($"record {owner.Name}(", source, StringComparison.Ordinal);
    }

    /// <summary>The parse and the read call <c>JsonRead</c> with no quoted key left.</summary>
    [Fact]
    public void NoJsonReadCallTakesAQuotedKey()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Health", "ResourceHealth.cs")));

        Assert.DoesNotMatch(QuotedKeyJsonRead, source);
        Assert.Contains("JsonRead.Generated(root)", source, StringComparison.Ordinal);
    }

    [GeneratedRegex("JsonRead\\.\\w+\\([^)]*\"[^)]*\\)")]
    private static partial Regex QuotedKeyJsonRead { get; }

    /// <summary>A reading under <c>resources.&lt;group&gt;[].health</c> brings every field to the reading.</summary>
    [Fact]
    public void EveryFieldOfAHealthSectionArrivesOnTheReading()
    {
        var checkedAt = Containers.Read.AddMinutes(-12);
        var report = Containers.Report(Containers.Reading.Of(
            Containers.KeyVault, "Degraded", ResourceHealthReading.FromProvisioningState, checkedAt, "Slow answers"));

        var reading = report.Find(Containers.KeyVault);

        Assert.NotNull(reading);
        Assert.Equal("degraded", reading.Status);
        Assert.Equal(ResourceHealthReading.FromProvisioningState, reading.Source);
        Assert.Equal(checkedAt, reading.CheckedAt);
        Assert.Equal("Slow answers", reading.Summary);
        Assert.Equal(Containers.Read, report.Generated);
    }

    /// <summary>A record without <c>id</c> or without <c>health</c> is skipped; its neighbour is still read.</summary>
    [Fact]
    public void ARecordMissingIdOrHealthIsSkipped()
    {
        var report = ResourceHealthReport.Parse($$"""
            { "resources": { "prod": [
                { "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-12T09:00:00Z" } },
                { "id": "{{Containers.KeyVault}}" },
                { "id": "{{Prod}}", "health": { "status": "available", "source": "resourceHealth", "checkedAt": "2026-10-12T09:00:00Z" } }
            ] } }
            """);

        Assert.NotNull(report);
        Assert.Single(report.Readings);
        Assert.Null(report.Find(Containers.KeyVault));
        Assert.Equal("available", report.Find(Prod)?.Status);
    }
}
