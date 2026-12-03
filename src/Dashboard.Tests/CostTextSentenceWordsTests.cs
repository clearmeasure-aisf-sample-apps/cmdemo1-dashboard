using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The four whole sentences <see cref="CostText" /> says for a cost, pinned word for word through the public and
/// internal API: <see cref="CostText.AsOf" />, <see cref="CostText.Services" />, the internal
/// <c>CostText.EstimateShare</c> and <see cref="CostText.Estimate" />. Every word of each sentence comes from a named,
/// doc-commented private const of <see cref="CostText" /> (the leads, the brackets, the subject), and the rendered
/// output is the same the dashboard has always said - including the null cases the file gives no day, no service or
/// no amount for, and the non-USD currency the amount is said by its code, not its sign.
/// </summary>
public class CostTextSentenceWordsTests
{
    /// <summary>The moment the words are said at: the one the existing cost pins count from, not the clock's.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>The report the sentences are said of: USD, its day the one the rendering stands the day after.</summary>
    private static CostReport Report(string? currency) => new(null, currency, new DateOnly(2026, 10, 3), null, []);

    /// <summary>The three sums of a cost; a sum Azure did not give is null.</summary>
    private static CostAmounts Amounts(double? yesterday, double? last7Days, double? monthToDate) =>
        new(yesterday, last7Days, monthToDate);

    /// <summary>
    /// The method the app keeps to itself: the share clause, internal and static on a public class that declares no
    /// <c>InternalsVisibleTo</c>, so it is pinned through reflection the way the app's other internals are pinned.
    /// </summary>
    private static readonly MethodInfo EstimateShare =
        typeof(CostText).GetMethod("EstimateShare", BindingFlags.NonPublic | BindingFlags.Static, [typeof(double)])!;

    /// <summary>The share clause the method says for a share, taken by reflection whatever the viewer's culture.</summary>
    private static string Share(double share) => (string)EstimateShare.Invoke(null, [share])!;

    // --------------------------------------------------------------- AsOf

    /// <summary>The day the numbers include, with its zone: the lead, the date, the bracketed zone, in invariant words.</summary>
    [Fact]
    public void AsOfSaysTheLeadTheDateAndTheBracketedZone() =>
        Assert.Equal("as of 2026-10-06 (UTC)", CostText.AsOf(new DateOnly(2026, 10, 6)));

    /// <summary>A file that names no day says nothing: <see cref="CostText.AsOf" /> is null, not the empty lead.</summary>
    [Fact]
    public void AsOfOfAFileThatNamesNoDayIsNothing() =>
        Assert.Null(CostText.AsOf(null));

    // --------------------------------------------------------------- Services

    /// <summary>
    /// The services that cost most this month, said by the lead, the label, the month and the services joined by the
    /// owner's separator: <c>Most this month: SQL Database $0.97, Azure Container Apps $0.62</c>.
    /// </summary>
    [Fact]
    public void ServicesSayTheLeadTheLabelAndTheJoinedServices()
    {
        CostService[] services =
        [
            new("SQL Database", 0.97),
            new("Azure Container Apps", 0.62)
        ];

        Assert.Equal("Most this month: SQL Database $0.97, Azure Container Apps $0.62",
            CostText.Services(services, Report("USD"), Now));
    }

    /// <summary>A service without a month-to-date amount is said with the dash, the sentence's words unchanged.</summary>
    [Fact]
    public void ServicesWithoutAnAmountSayTheDash()
    {
        CostService[] services =
        [
            new("SQL Database", null)
        ];

        Assert.Equal("Most this month: SQL Database —", CostText.Services(services, Report("USD"), Now));
    }

    /// <summary>The non-USD currency is said by its code after the number, not by its sign: the sentence's words hold.</summary>
    [Fact]
    public void ServicesOfAnotherCurrencySayTheCodeAfterTheNumber()
    {
        CostService[] services =
        [
            new("SQL Database", 0.97)
        ];

        Assert.Equal("Most this month: SQL Database 0.97 EUR", CostText.Services(services, Report("EUR"), Now));
    }

    /// <summary>A file that names no service says nothing: <see cref="CostText.Services" /> is null, not the lead alone.</summary>
    [Fact]
    public void ServicesOfAFileThatNamesNoneIsNothing()
    {
        Assert.Null(CostText.Services([], Report("USD"), Now));
        Assert.Null(CostText.Services(null, Report("USD"), Now));
    }

    // --------------------------------------------------------------- EstimateShare

    /// <summary>The share clause, bracketed, at the share it rounds to: the open bracket, the percent, the sign and the tail.</summary>
    [Fact]
    public void EstimateShareSaysTheBracketedPercentAndTheTail() =>
        Assert.Equal(" (20 % of what all pods request)", Share(0.2));

    /// <summary>The share clause stays the dashboard's words under a viewer of another culture: the percent, the space,
    /// the sign and the tail are pinned by the invariant culture, and the viewer's turns none of them.</summary>
    [Fact]
    public void EstimateShareStaysTheDashboardWordsUnderAGermanViewer() =>
        ViewerCulture.German(() => Assert.Equal(" (20 % of what all pods request)", Share(0.2)));

    // --------------------------------------------------------------- Estimate

    /// <summary>
    /// The estimate's sentence with its share clause: the lead, the amount, the month, the subject and the bracketed
    /// share clause the method says: <c>plus about $2.69 this month of what the environments share (20 % of what all
    /// pods request)</c>.
    /// </summary>
    [Fact]
    public void EstimateSaysTheLeadTheAmountTheMonthTheSubjectAndTheShare() =>
        Assert.Equal(
            "plus about $2.69 this month of what the environments share (20 % of what all pods request)",
            CostText.Estimate(new CostEstimate(0.2, Amounts(null, null, 2.69)), Report("USD"), Now));

    /// <summary>The estimate's sentence without a share: the subject ends where the bracket would have begun, and no
    /// empty bracket is left behind.</summary>
    [Fact]
    public void EstimateWithoutAShareEndsAtTheSubject() =>
        Assert.Equal(
            "plus about $2.69 this month of what the environments share",
            CostText.Estimate(new CostEstimate(null, Amounts(null, null, 2.69)), Report("USD"), Now));

    /// <summary>The estimate's sentence in another currency: the amount is said by its code, and the rest of the
    /// sentence is the words the dashboard says.</summary>
    [Fact]
    public void EstimateOfAnotherCurrencySaysTheCodeAfterTheNumber() =>
        Assert.Equal(
            "plus about 2.69 EUR this month of what the environments share (20 % of what all pods request)",
            CostText.Estimate(new CostEstimate(0.2, Amounts(null, null, 2.69)), Report("EUR"), Now));

    /// <summary>An estimate with no amount for the month says nothing: the sentence is null, not the lead alone.</summary>
    [Fact]
    public void EstimateWithoutAMonthToDateAmountIsNothing() =>
        Assert.Null(CostText.Estimate(new CostEstimate(0.2, Amounts(null, null, null)), Report("USD"), Now));

    /// <summary>No estimate at all says nothing: the sentence is null.</summary>
    [Fact]
    public void EstimateOfNothingIsNothing() =>
        Assert.Null(CostText.Estimate(null, Report("USD"), Now));
}
