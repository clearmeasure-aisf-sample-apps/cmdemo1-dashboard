using System.Reflection;
using Dashboard.Work;

namespace Dashboard.Tests;

/// <summary>
/// The bot's part separator: <c>Work.WorkBotText.PartSeparator</c> (the middle dot <c> · </c> that joins the parts of a
/// column-stay line and a pull line). It is a private name, but its value is the one <see cref="WorkMeasureText.PartSeparator" />
/// holds, the way <c>WorkCostText.PartSeparator</c> does (<see cref="CostPartSeparatorOwnerTests"/>). <c>Dashboard</c>
/// declares <c>InternalsVisibleTo Dashboard.Tests</c>, so the owner is referenced directly; only the private alias is
/// pinned by reflection, and a source guard asserts the bot file holds no second quoted copy of the dot.
/// </summary>
public class WorkBotTextPartSeparatorOwnerTests
{
    private static FieldInfo WorkBotField =>
        typeof(WorkBotText).GetField("PartSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The bot line's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Fact]
    public void TheWorkBotLineReadsTheOwner()
    {
        Assert.True(WorkBotField.IsLiteral, "WorkBotText.PartSeparator is a compile-time const.");
        Assert.Equal(WorkMeasureText.PartSeparator, WorkBotField.GetValue(null));
    }

    /// <summary>
    /// <c>src/Dashboard/Work/WorkBotText.cs</c> holds no quoted <c>" · "</c> literal and names the owner instead, so the
    /// quoted dot stays in <c>WorkMeasureText.cs</c> alone (the other readers are pinned by
    /// <see cref="CostPartSeparatorOwnerTests.TheQuotedLiteralStaysInOneFile"/>).
    /// </summary>
    [Fact]
    public void TheWorkBotFileHoldsNoQuotedCopyOfTheDot()
    {
        const string literal = "\" · \"";
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dashboard", "Work", "WorkBotText.cs"));

        Assert.DoesNotContain(literal, source, StringComparison.Ordinal);
        Assert.Contains("WorkMeasureText.PartSeparator", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// A closed stay: <c>Review · 45 min</c>, the column and the length joined by the owner's value.
    /// </summary>
    [Fact]
    public void TheStayLineJoinsColumnAndLengthWithTheOwner()
    {
        var stay = new ColumnStay("Review", WorkRecords.At(1), TimeSpan.FromMinutes(45), Open: false);

        Assert.Equal($"Review{WorkMeasureText.PartSeparator}45 min", WorkBotText.Stay(stay));
    }

    /// <summary>
    /// A pull with state, checks, merged-at and sha: <c>#912 · closed · checks passed · merged 2 h ago · abcdef1</c>,
    /// the parts joined by the owner's value.
    /// </summary>
    [Fact]
    public void ThePullLineJoinsItsPartsWithTheOwner()
    {
        var pull = new WorkPullRequest(
            912,
            null,
            "closed",
            new DateTimeOffset(2026, 11, 9, 22, 0, 0, TimeSpan.Zero),
            "abcdef1234567890",
            Checks: "passed");
        var now = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var separator = WorkMeasureText.PartSeparator;

        Assert.Equal(
            $"#912{separator}closed{separator}checks passed{separator}merged 2 h ago{separator}abcdef1",
            WorkBotText.PullLine(pull, now));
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
