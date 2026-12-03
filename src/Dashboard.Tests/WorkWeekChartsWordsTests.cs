using System.Globalization;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkWeekCharts.MergedAndDeployed" /> says its sentence from named words only: pinned here are the
/// sentence itself and that its count separator reads <see cref="CardParts.PartSeparator" />.
/// </summary>
public class WorkWeekChartsWordsTests
{
    /// <summary>Who, the merged count and the deployed count make the exact sentence.</summary>
    [Fact]
    public void MergedAndDeployedKeepsItsExactWords() =>
        Assert.Equal(
            "alpha: 3 merged, 1 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "alpha", 3, 1));

    /// <summary>Zero counts are said, not left out.</summary>
    [Fact]
    public void MergedAndDeployedSaysZeroCounts() =>
        Assert.Equal(
            "Week: 0 merged, 0 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "Week", 0, 0));

    /// <summary>The private <c>CountSeparator</c> is a compile-time const equal to <see cref="CardParts.PartSeparator" />.</summary>
    [Fact]
    public void CountSeparatorReadsCardPartsPartSeparator()
    {
        var field = typeof(WorkWeekCharts).GetField("CountSeparator", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "WorkWeekCharts.CountSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }
}
