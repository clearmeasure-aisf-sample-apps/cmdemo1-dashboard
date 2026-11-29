using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The single owner of the word <c>Degraded</c> (#2430): <see cref="HealthDetailText.DegradedWord" /> is the one place
/// the display label is written, and <c>ResourceHealthText</c> reads it from there instead of carrying its own copy,
/// the way it already reads <see cref="HealthDetailText.NotKnown" /> (#2055). The two homes of the word could not
/// drift apart: a degraded box on the Resource Health line and a degraded check on the health tile must say one word,
/// and a drifted word would also quietly change which badge <c>ResourceHealthText</c> ranks a degraded reading as.
/// The app declares no <c>InternalsVisibleTo</c>, so the owner const is pinned by reflection (the repo's pattern for
/// internal members); the rest is pinned through the public <see cref="HealthDetailText.Label" /> and
/// <see cref="ResourceHealthText.Label" /> behaviour, the way <c>NotKnownOwnershipTests</c> pins #2055.
/// </summary>
public class DegradedWordOwnerTests
{
    private static readonly ResourceHealthReports Health = new(new DateTimeOffset(2026, 10, 4, 21, 37, 0, TimeSpan.Zero));

    /// <summary>The owner holds the one display word for a degraded check: <c>Degraded</c>, capital D, the exact
    /// letters the health tile has always shown. The internal const is read by <c>NonPublic</c> reflection, as the app
    /// declares no <c>InternalsVisibleTo</c>.</summary>
    [Fact]
    public void TheOwnerConstSaysDegraded()
    {
        var field = typeof(HealthDetailText).GetField("DegradedWord", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "DegradedWord must stay a const so ResourceHealthText's Rank switch keeps matching it");
        Assert.Equal("Degraded", field.GetRawConstantValue());
    }

    /// <summary>The health tile's own word for <see cref="CheckState.Degraded" /> is the owner's word: the label and
    /// the const it stands on cannot split.</summary>
    [Fact]
    public void TheHealthTileLabelOfADegradedCheckIsTheOwnersWord() =>
        Assert.Equal("Degraded", HealthDetailText.Label(CheckState.Degraded));

    /// <summary>
    /// The Resource Health label for a <c>degraded</c> reading is the same word the health tile says for the same
    /// state: <see cref="ResourceHealthText.Label" /> reads its <c>Degraded</c> const from
    /// <see cref="HealthDetailText.DegradedWord" />, so a degraded box on the Resource Health line and a degraded check
    /// on the health tile show one word, not two.
    /// </summary>
    [Fact]
    public void TheResourceHealthLabelOfADegradedReadingIsTheHealthTilesWord() =>
        Assert.Equal(
            HealthDetailText.Label(CheckState.Degraded),
            ResourceHealthText.Label(Health.Said("degraded")));

    /// <summary>
    /// A box of one degraded and one available resource still shows <c>Degraded</c> as the worst badge and counts each
    /// state: the <c>Rank</c> switch, which matches the <c>Degraded</c> const by value, still recognizes the word the
    /// owner holds, so the badge order is unchanged by reading the word from <see cref="HealthDetailText.DegradedWord" />.
    /// </summary>
    [Fact]
    public void ABoxOfOneDegradedAndOneAvailableSaysDegradedAsTheWorstBadge()
    {
        var report = Health.Report(
            ("/s/slow", Health.Said("degraded")),
            ("/s/up", Health.Said("available")));

        var words = ResourceHealthText.Of(["/s/slow", "/s/up"], report, Health.Read, TimeZoneInfo.Utc)!;

        Assert.Equal("Degraded", words.Label);
        Assert.Equal("1 degraded · 1 available, just now", words.Line);
        Assert.Equal(HealthDetailText.Label(CheckState.Degraded), words.Label);
    }
}
