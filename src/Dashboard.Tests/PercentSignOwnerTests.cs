using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the percent sign: <see cref="Shares.PercentSign" /> is read by every class that says a
/// percent, so the sign cannot drift between the CPU tile, the CPU trend, the availability line and the
/// rework rate. The source guard asserts each file reads <see cref="Shares.PercentSign" /> and holds no
/// second copy of the literal. <see cref="VitalsText.PercentSign" /> is internal and the app declares no
/// <c>InternalsVisibleTo</c>, so it is pinned by reflection, the way the other internal reads are pinned.
/// </summary>
public class PercentSignOwnerTests
{
    /// <summary>
    /// The CPU tile's sign is the one const: <see cref="VitalsText.PercentSign" /> reads
    /// <see cref="Shares.PercentSign" />, so a change in <see cref="Shares" /> reaches the tile and the trend
    /// together. Pinned by reflection because the const is internal.
    /// </summary>
    [Fact]
    public void VitalsTextReadsTheOnePercentSign()
    {
        var field = typeof(VitalsText).GetField("PercentSign", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "PercentSign is a compile-time const.");
        Assert.Equal(Shares.PercentSign, field.GetValue(null));
    }

    /// <summary>
    /// Each of the three files that once kept its own copy of the sign now reads
    /// <see cref="Shares.PercentSign" /> and holds no literal <c>" %"</c>.
    /// </summary>
    [Theory]
    [InlineData("ProcessVitals.cs", "Dashboard/Health")]
    [InlineData("DeliveryText.cs", "Dashboard/Health")]
    [InlineData("WorkMeasureText.cs", "Dashboard/Work")]
    public void TheSourceReadsSharesPercentSignAndHoldsNoLiteral(string file, string folder)
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", folder, file));

        Assert.Contains("Shares.PercentSign", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\" %\"", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// The CPU tile says <c>9 %</c> for a whole reading and <c>3.2 %</c> for a tenth below ten: the output
    /// ends in <see cref="Shares.PercentSign" />.
    /// </summary>
    [Theory]
    [InlineData(9, "9 %")]
    [InlineData(3.24, "3.2 %")]
    public void TheCpuTileEndsWithTheOnePercentSign(double percent, string words) =>
        Assert.Equal(words, VitalsText.Cpu(percent));

    /// <summary>
    /// The availability percent of a window with reports ends in <see cref="Shares.PercentSign" />:
    /// <c>95.8 %</c> for 23 of 24, <c>100 %</c> for 1 of 1, and the dash for a window with no report.
    /// </summary>
    [Theory]
    [InlineData(24, 23, "95.8 %")]
    [InlineData(1, 1, "100 %")]
    [InlineData(0, 0, "–")]
    public void TheAvailabilityPercentEndsWithTheOnePercentSign(int reports, int healthy, string words) =>
        Assert.Equal(words, AvailabilityText.Percent(new HealthWindow(reports, healthy)));

    /// <summary>
    /// The work rework rate of a fraction ends in <see cref="Shares.PercentSign" />: <c>12.5 %</c> for a
    /// rate of 0.125.
    /// </summary>
    [Fact]
    public void TheWorkReworkRateEndsWithTheOnePercentSign() =>
        Assert.Equal("12.5" + Shares.PercentSign, WorkItemsText.Rework(new WorkRework(null, null, 0.125)));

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
