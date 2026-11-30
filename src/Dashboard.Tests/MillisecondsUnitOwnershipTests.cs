namespace Dashboard.Tests;

/// <summary>
/// The millisecond word has one owner, <see cref="TimeText.MillisecondsUnit"/> (#2841): a probe latency from
/// <see cref="HistoryText.Milliseconds"/> and a health-check entry duration from <see cref="HealthDetailText.Duration"/>
/// both read it, so the two can never be said in different units. The text the dashboard shows is unchanged.
/// </summary>
public class MillisecondsUnitOwnershipTests
{
    /// <summary>The owner says the word the dashboard has always shown.</summary>
    [Fact]
    public void MillisecondsUnitIsMs() => Assert.Equal("ms", TimeText.MillisecondsUnit);

    /// <summary><see cref="HistoryText.Milliseconds"/> is the count, a space, then the owner's word: <c>85 ms</c>.</summary>
    [Fact]
    public void ProbeLatencyReadsTheOwnersWord()
    {
        var latency = HistoryText.Milliseconds(85);

        Assert.Equal("85 " + TimeText.MillisecondsUnit, latency);
        Assert.Equal("85 ms", latency);
    }

    /// <summary>The p95 latency, built on <see cref="HistoryText.Milliseconds"/>, still reads <c>p95 85 ms</c>.</summary>
    [Fact]
    public void Percentile95StaysTheSame()
    {
        var p95 = HistoryText.Percentile95(85);

        Assert.Equal("p95 85 " + TimeText.MillisecondsUnit, p95);
        Assert.Equal("p95 85 ms", p95);
    }

    /// <summary>A sub-second entry duration ends in the owner's word: <c>42.1 ms</c>.</summary>
    [Fact]
    public void SubSecondDurationReadsTheOwnersWord()
    {
        var duration = HealthDetailText.Duration(42.1);

        Assert.EndsWith(" " + TimeText.MillisecondsUnit, duration, StringComparison.Ordinal);
        Assert.Equal("42.1 ms", duration);
    }

    /// <summary>The floor phrase below the smallest shown tenth is built from the owner's word: <c>under 0.1 ms</c>.</summary>
    [Fact]
    public void FloorPhraseReadsTheOwnersWord()
    {
        var floor = HealthDetailText.Duration(0.01);

        Assert.Equal("under 0.1 " + TimeText.MillisecondsUnit, floor);
        Assert.Equal("under 0.1 ms", floor);
    }

    /// <summary>
    /// The quoted word is spelled once in the app's C#: only <c>TimeText.cs</c> writes <c>"ms"</c>, and no file writes
    /// a hand-typed <c> ms"</c> after a number.
    /// </summary>
    [Fact]
    public void TheWordIsSpelledOnceInTheApp()
    {
        Assert.Equal(["TimeText.cs"], TestPaths.FilesSaying("\"ms\"", extensions: ["cs", "razor"]));
        Assert.Empty(TestPaths.FilesSaying(" ms\"", extensions: ["cs", "razor"]));
    }
}
