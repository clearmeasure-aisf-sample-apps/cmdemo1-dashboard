using System.Reflection;
using Dashboard.Health;
using Dashboard.Work;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the part separator: <c>Work.WorkMeasureText.PartSeparator</c> (the middle dot <c> · </c> that
/// joins the parts of a stats-strip or cost line). <see cref="WorkCostText" /> and <see cref="CostText" /> each keep
/// a private name for it but read the value from the owner, the way <c>WorkMeasureText.PercentSuffix</c> reads
/// <see cref="Shares.PercentSign" />. The app declares no <c>InternalsVisibleTo</c>, so the internal and private
/// consts are pinned by reflection and the source guard asserts no file keeps a second quoted literal.
/// </summary>
public class CostPartSeparatorOwnerTests
{
    private static readonly Assembly App = typeof(WorkItemsText).Assembly;

    private static FieldInfo Owner =>
        App.GetType("Dashboard.Work.WorkMeasureText", throwOnError: true)!
            .GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static FieldInfo WorkCostField =>
        App.GetType("Dashboard.Work.WorkCostText", throwOnError: true)!
            .GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The owner holds the middle dot as a compile-time const: <c> · </c>.</summary>
    [Fact]
    public void TheOwnerHoldsTheMiddleDotConst()
    {
        Assert.True(Owner.IsLiteral, "WorkMeasureText.PartSeparator is a compile-time const.");
        Assert.Equal(" · ", Owner.GetValue(null));
    }

    /// <summary>The work cost line's private name is a const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheWorkCostLineReadsTheOwner()
    {
        Assert.True(WorkCostField.IsLiteral, "WorkCostText.PartSeparator is a compile-time const.");
        Assert.Equal(Owner.GetValue(null), WorkCostField.GetValue(null));
    }

    /// <summary>The health cost line's private name is a const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheCostLineReadsTheOwner()
    {
        var field = typeof(CostText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "CostText.PartSeparator is a compile-time const.");
        Assert.Equal(Owner.GetValue(null), field.GetValue(null));
    }

    /// <summary>
    /// The quoted literal <c>" · "</c> lives in one file only, <c>WorkMeasureText.cs</c>; the two other files name the
    /// owner and hold no quoted copy of the dot.
    /// </summary>
    [Theory]
    [InlineData("WorkMeasureText.cs", "Dashboard/Work", true)]
    [InlineData("WorkCostText.cs", "Dashboard/Work", false)]
    [InlineData("CostReport.cs", "Dashboard/Health", false)]
    public void TheQuotedLiteralStaysInOneFile(string file, string folder, bool holdsTheLiteral)
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", folder, file));

        if (holdsTheLiteral)
        {
            Assert.Equal(1, source.Split(literal).Length - 1);
        }
        else
        {
            Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
            Assert.Contains("WorkMeasureText.PartSeparator", source, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Metered items with a published total and a note: <c>$2.00 per item · $18.00 total · the note</c>, the parts
    /// joined by the owner's value.
    /// </summary>
    [Fact]
    public void TheWorkCostLineJoinsItsPartsAndTheNoteWithTheOwner()
    {
        var items = Enumerable.Repeat(WorkRecords.Item(cost: 2.0), 9).ToList();

        Assert.Equal(
            $"$2.00 per item{Owner.GetValue(null)!}$18.00 total{Owner.GetValue(null)!}the bot ran twice",
            WorkItemsText.Cost(new WorkCost(18.0, "the bot ran twice"), items));

        // Without a note the line stops after the total; without a published total the sum of the items wins.
        Assert.Equal($"$2.00 per item{Owner.GetValue(null)!}$18.00 total", WorkItemsText.Cost(new WorkCost(18.0, null), items));
        Assert.Equal($"$2.00 per item{Owner.GetValue(null)!}$18.00 total", WorkItemsText.Cost(null, items));
    }

    /// <summary>
    /// The health cost line joins its parts with the owner's value: <c>$1.52 yesterday · $9.80 in 7 days ·
    /// $11.02 this month · as of 2026-10-06 (UTC)</c>.
    /// </summary>
    [Fact]
    public void TheCostLineJoinsItsPartsWithTheOwner()
    {
        var report = CostReport.Parse("""
            { "currency": "USD", "asOf": "2026-10-06",
              "environments": [ { "name": "uat", "yesterday": 1.52, "last7Days": 9.8, "monthToDate": 11.02 } ] }
            """)!;
        var now = new DateTimeOffset(2026, 10, 7, 0, 0, 0, TimeSpan.Zero);
        var separator = (string)Owner.GetValue(null)!;

        Assert.Equal(
            $"$1.52 yesterday{separator}$9.80 in 7 days{separator}$11.02 this month{separator}as of 2026-10-06 (UTC)",
            CostText.Line(report.Find("uat")!.Amounts, report, now));
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Dashboard.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Dashboard.sln not found above the test output.");
    }
}
