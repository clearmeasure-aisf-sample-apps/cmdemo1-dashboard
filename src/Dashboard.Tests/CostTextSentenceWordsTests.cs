namespace Dashboard.Tests;

/// <summary>
/// The four sentence builders of <see cref="CostText" /> that name their words as private consts: <see cref="CostText.AsOf"
/// />, <see cref="CostText.Services" />, <see cref="CostText.EstimateShare" /> and <see cref="CostText.Estimate" />.
/// Each of them is pinned here on the whole sentence it renders, through the public or internal API, so that a
/// change to any of the named consts — the leads, the brackets, the label lead, the subject, the tail — is caught
/// by this file rather than by a test that only reads a fragment. The pins use the same fixture shape the existing
/// cost tests use: a hand-built <see cref="CostReport" />, a fixed <c>now</c> in UTC, and the invariant culture, so
/// nothing here depends on the viewer's calendar or the machine's clock.
/// <para>
/// The non-USD currency case covers the <c>Money</c> path inside each sentence (the amount is said with its
/// currency code, not a dollar sign), and the null cases pin the four methods' refusal to render: no
/// <c>asOf</c> in the report, an empty service list, an estimate with no month-to-date amount, and an estimate
/// with no share. Each of those is a null or an empty-string, not a sentence with a dash in it.
/// </para>
/// </summary>
public class CostTextSentenceWordsTests
{
    /// <summary>The fixed moment of the rendering, the same instant the existing cost tests count from.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>The last complete UTC day: the day before <see cref="Now" />.</summary>
    private static readonly DateOnly Day = new(2026, 10, 3);

    /// <summary>A USD report with a day, used by the AsOf and Services pins.</summary>
    private static CostReport UsdReport => new(null, "USD", Day, null, []);

    /// <summary>A EUR report with a day, used by the non-USD currency pins.</summary>
    private static CostReport EurReport => new(null, "EUR", Day, null, []);

    // ---------------------------------------------------------------- AsOf

    /// <summary>
    /// <see cref="CostText.AsOf" /> says <c>as of 2026-10-03 (UTC)</c> for a day the file names, reading the lead,
    /// the date format, the zone brackets and the zone name from their named consts. The whole sentence is pinned
    /// byte-for-byte.
    /// </summary>
    [Fact]
    public void AsOfSaysTheWholeSentenceForANamedDay() =>
        Assert.Equal("as of 2026-10-03 (UTC)", CostText.AsOf(Day));

    /// <summary>
    /// <see cref="CostText.AsOf" /> says nothing for a file that names no day: the method returns null, not a
    /// sentence with a dash in it.
    /// </summary>
    [Fact]
    public void AsOfSaysNothingForAFileThatNamesNoDay() =>
        Assert.Null(CostText.AsOf(null));

    // ---------------------------------------------------------------- Services

    /// <summary>
    /// <see cref="CostText.Services" /> says <c>Most this month: SQL Database $0.97, Azure Container Apps $0.62</c>
    /// for a report that names a day the rendering stands in (so the month is <c>this month</c>), reading the lead,
    /// the label lead and the service separator from their named consts. The whole sentence is pinned byte-for-byte.
    /// </summary>
    [Fact]
    public void ServicesSaysTheWholeSentenceForTheCurrentMonth()
    {
        CostService[] services =
        [
            new("SQL Database", 0.97),
            new("Azure Container Apps", 0.62)
        ];

        Assert.Equal("Most this month: SQL Database $0.97, Azure Container Apps $0.62",
            CostText.Services(services, UsdReport, Now));
    }

    /// <summary>
    /// <see cref="CostText.Services" /> says the month's name for a report that names a day in another month:
    /// <c>Most in September: SQL Database $0.97</c>, reading the lead, the label lead and the separator from their
    /// named consts.
    /// </summary>
    [Fact]
    public void ServicesSaysTheWholeSentenceForAnotherMonth()
    {
        var report = new CostReport(null, "USD", new DateOnly(2026, 9, 15), null, []);
        CostService[] services = [new("SQL Database", 0.97)];

        Assert.Equal("Most in September: SQL Database $0.97", CostText.Services(services, report, Now));
    }

    /// <summary>
    /// <see cref="CostText.Services" /> says nothing for an empty service list: the method returns null, not a
    /// sentence with no list.
    /// </summary>
    [Fact]
    public void ServicesSaysNothingForAnEmptyList() =>
        Assert.Null(CostText.Services([], UsdReport, Now));

    /// <summary>
    /// <see cref="CostText.Services" /> says nothing for a null service list: the method returns null.
    /// </summary>
    [Fact]
    public void ServicesSaysNothingForANullList() =>
        Assert.Null(CostText.Services(null, UsdReport, Now));

    // ---------------------------------------------------------------- EstimateShare

    /// <summary>
    /// <see cref="CostText.EstimateShare" /> says <c> (20 % of what all pods request)</c> for a share of
    /// <c>0.2</c>, reading the brackets, the percent format, the percent sign and the tail from their named
    /// consts. The whole clause is pinned byte-for-byte, including the leading space inside the opening bracket.
    /// </summary>
    [Fact]
    public void EstimateShareSaysTheWholeClauseForATwentieth() =>
        Assert.Equal(" (20 % of what all pods request)", CostText.EstimateShare(0.2));

    /// <summary>
    /// <see cref="CostText.EstimateShare" /> rounds half away from zero: a share of <c>0.125</c> says
    /// <c> (13 % of what all pods request)</c>, not <c> (12 %…</c> (half-to-even would give 12).
    /// </summary>
    [Fact]
    public void EstimateShareRoundsHalfAwayFromZero() =>
        Assert.Equal(" (13 % of what all pods request)", CostText.EstimateShare(0.125));

    /// <summary>
    /// <see cref="CostText.EstimateShare" /> says <c> (0 % of what all pods request)</c> for a share of zero: the
    /// clause is still a full sentence, with the brackets and the tail, even when the number is nothing.
    /// </summary>
    [Fact]
    public void EstimateShareSaysTheWholeClauseForZero() =>
        Assert.Equal(" (0 % of what all pods request)", CostText.EstimateShare(0));

    // ---------------------------------------------------------------- Estimate

    /// <summary>
    /// <see cref="CostText.Estimate" /> says <c>plus about $2.69 this month of what the environments share
    /// (20 % of what all pods request)</c> for an estimate with a share and a month-to-date amount, in a report
    /// that names a day the rendering stands in. The whole sentence is pinned byte-for-byte, reading the lead,
    /// the money, the month, the subject, the brackets, the percent and the tail from their named consts.
    /// </summary>
    [Fact]
    public void EstimateSaysTheWholeSentenceWithAShare()
    {
        var estimate = new CostEstimate(0.2, new CostAmounts(null, null, 2.69));

        Assert.Equal(
            "plus about $2.69 this month of what the environments share (20 % of what all pods request)",
            CostText.Estimate(estimate, UsdReport, Now));
    }

    /// <summary>
    /// <see cref="CostText.Estimate" /> says <c>plus about $2.69 this month of what the environments share</c>
    /// (with no share clause) for an estimate that has a month-to-date amount but no share: the sentence ends
    /// after the subject, with no trailing bracket.
    /// </summary>
    [Fact]
    public void EstimateSaysTheWholeSentenceWithoutAShare()
    {
        var estimate = new CostEstimate(null, new CostAmounts(null, null, 2.69));

        Assert.Equal(
            "plus about $2.69 this month of what the environments share",
            CostText.Estimate(estimate, UsdReport, Now));
    }

    /// <summary>
    /// <see cref="CostText.Estimate" /> says nothing for an estimate that has no month-to-date amount: the method
    /// returns null, not a sentence with a dash in it.
    /// </summary>
    [Fact]
    public void EstimateSaysNothingWhenThereIsNoMonthToDate()
    {
        var estimate = new CostEstimate(0.2, new CostAmounts(1.17, 2.69, null));

        Assert.Null(CostText.Estimate(estimate, UsdReport, Now));
    }

    /// <summary>
    /// <see cref="CostText.Estimate" /> says nothing for a null estimate: the method returns null.
    /// </summary>
    [Fact]
    public void EstimateSaysNothingForANullEstimate() =>
        Assert.Null(CostText.Estimate(null, UsdReport, Now));

    // ---------------------------------------------------------------- non-USD currency

    /// <summary>
    /// <see cref="CostText.Services" /> says the amount with its currency code (no dollar sign) for a non-USD
    /// report: <c>Most this month: SQL Database 0.97 EUR</c>, reading the lead, the label lead and the separator
    /// from their named consts, and the amount from <see cref="CostText.Money" />.
    /// </summary>
    [Fact]
    public void ServicesSaysTheAmountWithTheCurrencyCodeForNonUsd()
    {
        CostService[] services = [new("SQL Database", 0.97)];

        Assert.Equal("Most this month: SQL Database 0.97 EUR", CostText.Services(services, EurReport, Now));
    }

    /// <summary>
    /// <see cref="CostText.Estimate" /> says the amount with its currency code (no dollar sign) for a non-USD
    /// report: <c>plus about 2.69 EUR this month of what the environments share (20 % of what all pods
    /// request)</c>, reading the lead, the money, the month, the subject, the brackets, the percent and the tail
    /// from their named consts.
    /// </summary>
    [Fact]
    public void EstimateSaysTheAmountWithTheCurrencyCodeForNonUsd()
    {
        var estimate = new CostEstimate(0.2, new CostAmounts(null, null, 2.69));

        Assert.Equal(
            "plus about 2.69 EUR this month of what the environments share (20 % of what all pods request)",
            CostText.Estimate(estimate, EurReport, Now));
    }

    // ---------------------------------------------------------------- a comma-decimal viewer reads the same sentences

    /// <summary>
    /// The sentences are invariant: a viewer in a comma-decimal culture reads the same words, with the same
    /// decimal separator, the same brackets and the same percent sign. Pinned for <see cref="CostText.Estimate" />
    /// and <see cref="CostText.Services" />, the two sentences that contain a number.
    /// </summary>
    [Fact]
    public void ACommaDecimalViewerReadsTheSameSentences()
    {
        ViewerCulture.German(() =>
        {
            var estimate = new CostEstimate(0.2, new CostAmounts(null, null, 2.69));
            CostService[] services = [new("SQL Database", 0.97)];

            Assert.Equal(
                "plus about $2.69 this month of what the environments share (20 % of what all pods request)",
                CostText.Estimate(estimate, UsdReport, Now));
            Assert.Equal("Most this month: SQL Database $0.97", CostText.Services(services, UsdReport, Now));
        });
    }
}
