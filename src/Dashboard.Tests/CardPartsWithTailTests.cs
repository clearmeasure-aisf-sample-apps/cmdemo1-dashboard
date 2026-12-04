namespace Dashboard.Tests;

/// <summary>
/// <see cref="CardParts.WithTail" /> owns the per-label rule "the words, then a space and a tail when there is one":
/// only a null tail is left out, so an empty tail still gets its space. The package, place and pull-request labels
/// read it and give the same strings as before.
/// </summary>
public class CardPartsWithTailTests
{
    [Fact]
    public void WordsAndATailAreJoinedWithASpace()
    {
        Assert.Equal("Serilog 4.0.1", CardParts.WithTail("Serilog", "4.0.1"));
    }

    [Fact]
    public void WordsWithoutATailStandAlone()
    {
        Assert.Equal("MediatR", CardParts.WithTail("MediatR", null));
    }

    [Fact]
    public void AnEmptyTailStillGetsItsSpaceBecauseOnlyNullIsLeftOut()
    {
        Assert.Equal("tdd ", CardParts.WithTail("tdd", string.Empty));
    }

    [Theory]
    [InlineData("Serilog", "4.0.1", "Serilog 4.0.1")]
    [InlineData("MediatR", null, "MediatR")]
    public void APackageIsItsNameAndItsVersionWhenThereIsOne(string name, string? version, string expected)
    {
        Assert.Equal(expected, ApplicationText.Package(new ApplicationPackage(name, version)));
    }

    [Theory]
    [InlineData("tdd", "2.4.86", "tdd 2.4.86")]
    [InlineData("prod", null, "prod")]
    public void APlaceIsItsNameAndItsVersionWhenThereIsOne(string name, string? version, string expected)
    {
        Assert.Equal(expected, WorkItemsText.PlaceLabel(new WorkPlace(name, version, null)));
    }

    [Theory]
    [InlineData("merged", "#181 merged")]
    [InlineData(null, "#181")]
    public void APullIsItsLabelAndItsStateWhenThereIsOne(string? state, string expected)
    {
        var pull = new WorkPullRequest(181, null, state, null, null);
        var item = new WorkItem(new WorkItemIdentity(1, "An item", null, null, null), [], null, null, [], [pull], null, WorkItemEnvironments.None, null);

        Assert.Equal(expected, WorkItemsText.PullSummary(item));
    }
}
