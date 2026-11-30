namespace Dashboard.Tests;

/// <summary>
/// The millisecond word has one owner, <see cref="TimeText.MillisecondsUnit"/> (#2841): the probe latency of
/// <see cref="HistoryText.Milliseconds"/> and the entry duration of <see cref="HealthDetailText.Duration"/> both read
/// it, so a tile latency and a health-check duration can never drift into different units. The text the dashboard
/// shows is unchanged.
/// </summary>
public class MillisecondsUnitOwnershipTests
{
    /// <summary>The owner says the millisecond word as before: <c>ms</c>.</summary>
    [Fact]
    public void TheOwnerSaysMs() => Assert.Equal("ms", TimeText.MillisecondsUnit);

    /// <summary><see cref="HistoryText.Milliseconds"/> is the count, a space, then the owner's word: <c>85 ms</c>.</summary>
    [Fact]
    public void ProbeLatencyReadsTheOwnersWord()
    {
        Assert.Equal("85 " + TimeText.MillisecondsUnit, HistoryText.Milliseconds(85));
        Assert.Equal("85 ms", HistoryText.Milliseconds(85));
    }

    /// <summary>Zero and a negative count keep their invariant digits before the owner's word.</summary>
    [Theory]
    [InlineData(0, "0 ms")]
    [InlineData(-3, "-3 ms")]
    [InlineData(12345, "12345 ms")]
    public void ProbeLatencyKeepsItsDigits(int ms, string expected) =>
        Assert.Equal(expected, HistoryText.Milliseconds(ms));

    /// <summary>The p95 latency still reads <c>p95 85 ms</c>, its unit from the owner.</summary>
    [Fact]
    public void Percentile95StaysTheSame()
    {
        Assert.Equal("p95 85 ms", HistoryText.Percentile95(85));
        Assert.EndsWith(" " + TimeText.MillisecondsUnit, HistoryText.Percentile95(85), StringComparison.Ordinal);
    }

    /// <summary>A sub-second entry duration ends in the owner's word: <c>42.1 ms</c>.</summary>
    [Fact]
    public void SubSecondDurationReadsTheOwnersWord()
    {
        Assert.EndsWith(" " + TimeText.MillisecondsUnit, HealthDetailText.Duration(42.1), StringComparison.Ordinal);
        Assert.Equal("42.1 ms", HealthDetailText.Duration(42.1));
    }

    /// <summary>The floor phrase is still <c>under 0.1 ms</c>, built from the owner's word.</summary>
    [Fact]
    public void FloorPhraseReadsTheOwnersWord()
    {
        Assert.Equal("under 0.1 " + TimeText.MillisecondsUnit, HealthDetailText.Duration(0.01));
        Assert.Equal("under 0.1 ms", HealthDetailText.Duration(0.01));
    }

    /// <summary>The quoted word <c>"ms"</c> is spelled in one app source file only, its owner's.</summary>
    [Fact]
    public void TheQuotedWordIsSpelledOnlyByItsOwner() =>
        Assert.Equal(["TimeText.cs"], TestPaths.FilesSaying("\"ms\"", extensions: ["cs", "razor"]));

    /// <summary>No app source spells the word inline after a number: no <c> ms"</c> literal tail.</summary>
    [Fact]
    public void NoSourceSpellsTheWordInline() =>
        Assert.Empty(TestPaths.FilesSaying(" ms\"", extensions: ["cs", "razor"]));
}
