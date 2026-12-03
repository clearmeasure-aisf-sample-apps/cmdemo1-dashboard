using System.Globalization;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkWeekCharts.MergedAndDeployed" /> builds its sentence only from named words, and its count separator
/// reads <see cref="CardParts.PartSeparator" /> so it cannot drift from the card-wide comma list.
/// </summary>
public class WorkWeekChartsWordsTests
{
    /// <summary>Who, the merged count and the deployed count read as one sentence.</summary>
    [Fact]
    public void MergedAndDeployedSaysWhoThenBothCounts() =>
        Assert.Equal(
            "alpha: 3 merged, 1 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "alpha", 3, 1));

    /// <summary>Zero counts are still said, not dropped.</summary>
    [Fact]
    public void MergedAndDeployedSaysZeroCounts() =>
        Assert.Equal(
            "Week: 0 merged, 0 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "Week", 0, 0));

    /// <summary>The private <c>CountSeparator</c> is a compile-time const that reads <see cref="CardParts.PartSeparator" />.</summary>
    [Fact]
    public void CountSeparatorReadsCardPartsPartSeparator()
    {
        var field = typeof(WorkWeekCharts).GetField("CountSeparator", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "WorkWeekCharts.CountSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }
}
