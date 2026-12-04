namespace Dashboard.Tests;

/// <summary>
/// The one "words, then a space and a tail when there is one" rule, owned by <c>CardParts.WithTail</c> and read by
/// <see cref="ApplicationText.Package" /> and <see cref="WorkItemsText" />'s place label, pull summary and named titles,
/// pinned so the strings stay the same as when each site typed its own null check and space.
/// </summary>
public class CardPartsWithTailTests
{
    private static WorkItem ItemWith(params WorkPullRequest[] pulls) =>
        new(
            new WorkItemIdentity(7, "Item 7", null, null, "Done"),
            [],
            null,
            null,
            [],
            pulls,
            null,
            WorkItemEnvironments.None,
            null);

    [Fact]
    public void WordsAndATailAreJoinedWithOneSpace() =>
        Assert.Equal("Serilog 4.0.1", CardParts.WithTail("Serilog", "4.0.1"));

    [Fact]
    public void WordsWithoutATailStandAlone() =>
        Assert.Equal("MediatR", CardParts.WithTail("MediatR", null));

    [Fact]
    public void AnEmptyTailIsStillSaidBecauseOnlyNullIsLeftOut() =>
        Assert.Equal("tdd ", CardParts.WithTail("tdd", string.Empty));

    [Fact]
    public void APackageNamesItsVersionWhenItHasOne()
    {
        Assert.Equal("Serilog 4.0.1", ApplicationText.Package(new ApplicationPackage("Serilog", "4.0.1")));
        Assert.Equal("MediatR", ApplicationText.Package(new ApplicationPackage("MediatR", null)));
    }

    [Fact]
    public void APlaceLabelNamesItsVersionWhenItHasOne()
    {
        Assert.Equal("tdd 2.4.86", WorkItemsText.PlaceLabel(new WorkPlace("tdd", "2.4.86", null)));
        Assert.Equal("uat", WorkItemsText.PlaceLabel(new WorkPlace("uat", null, null)));
    }

    [Fact]
    public void APullSummarySaysEachStateWhenThereIsOne()
    {
        var item = ItemWith(
            new WorkPullRequest(181, null, "merged", null, null),
            new WorkPullRequest(182, null, null, null, null),
            new WorkPullRequest(null, null, "open", null, null));

        Assert.Equal("#181 merged, #182, Pull request open", WorkItemsText.PullSummary(item));
    }

    [Fact]
    public void APullTitleNamesItsNumberWhenItHasOne()
    {
        Assert.Equal("Pull request #181" + LinkText.GitHubSuffix, WorkItemsText.PullTitle(new WorkPullRequest(181, null, null, null, null)));
        Assert.Equal("Pull request" + LinkText.GitHubSuffix, WorkItemsText.PullTitle(new WorkPullRequest(null, null, null, null, null)));
    }
}
