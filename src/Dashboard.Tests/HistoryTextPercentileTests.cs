namespace Dashboard.Tests;

/// <summary>
/// The 95th-percentile latency phrase <c>p95 85 ms</c> is owned by <see cref="HistoryText.Percentile95" />:
/// the lead word and the millisecond unit come from the same class that owns <see cref="HistoryText.Milliseconds" />,
/// so a change to either word is made in one file. Invariant under the reader's culture.
/// </summary>
public class HistoryTextPercentileTests
{
    [Fact]
    public void Percentile95IsTheP95Phrase() =>
        Assert.Equal("p95 85 ms", HistoryText.Percentile95(85));

    [Fact]
    public void Percentile95IsInvariantUnderAFinnishReader() =>
        Assert.Equal("p95 85 ms", CultureScope.Says("fi-FI", () => HistoryText.Percentile95(85)));

    [Fact]
    public void Percentile95EqualsTheLeadWordPlusMilliseconds()
    {
        const int n = 12;
        Assert.Equal("p95 " + HistoryText.Milliseconds(n), HistoryText.Percentile95(n));
    }
}
