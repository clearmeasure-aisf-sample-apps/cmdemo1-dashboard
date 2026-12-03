using System.Globalization;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="WorkWeekCharts.MergedAndDeployed" /> says its sentence from named words: the who lead, the merged tail,
/// the count separator (read from <see cref="CardParts.PartSeparator" />) and the deployed tail. Pinned here are the
/// exact sentence and the separator's owner.
/// </summary>
public class WorkWeekChartsWordsTests
{
    /// <summary>A named who with counts says the whole sentence, word for word.</summary>
    [Fact]
    public void MergedAndDeployedSaysTheExactSentence() =>
        Assert.Equal(
            "alpha: 3 merged, 1 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "alpha", 3, 1));

    /// <summary>Zero counts still say both counts.</summary>
    [Fact]
    public void MergedAndDeployedSaysZeroCounts() =>
        Assert.Equal(
            "Week: 0 merged, 0 deployed to prod",
            WorkWeekCharts.MergedAndDeployed(CultureInfo.InvariantCulture, "Week", 0, 0));

    /// <summary>
    /// <see cref="WorkWeekCharts" />'s private <c>CountSeparator</c> is a compile-time const that reads
    /// <see cref="CardParts.PartSeparator" />.
    /// </summary>
    [Fact]
    public void CountSeparatorReadsCardPartsPartSeparator()
    {
        var field = typeof(WorkWeekCharts).GetField("CountSeparator", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, "WorkWeekCharts.CountSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }
}
