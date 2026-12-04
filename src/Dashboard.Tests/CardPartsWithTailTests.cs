namespace Dashboard.Tests;

/// <summary>
/// <c>CardParts.WithTail</c> owns the "words, then a space and an optional tail" label rule that a package, a serving
/// place, a pull request's state and a numbered work item or pull request all read: only a null tail is left out.
/// The readers are pinned to the strings they gave before they shared the owner.
/// </summary>
public class CardPartsWithTailTests
{
    private static WorkItem Item(params WorkPullRequest[] pulls) =>
        new(new WorkItemIdentity(1, "An item", null, null, null), [], null, null, [], pulls, null, WorkItemEnvironments.None, null);

    private static WorkPullRequest Pull(int? number, string? state) => new(number, null, state, null, null);

    // ---- the owner ----

    [Fact]
    public void ATailFollowsTheWordsAfterOneSpace() =>
        Assert.Equal("Serilog 4.0.1", CardParts.WithTail("Serilog", "4.0.1"));

    [Fact]
    public void ANullTailLeavesTheWordsAlone() =>
        Assert.Equal("MediatR", CardParts.WithTail("MediatR", null));

    [Fact]
    public void AnEmptyTailIsStillSaidBecauseOnlyNullIsLeftOut() =>
        Assert.Equal("tdd ", CardParts.WithTail("tdd", ""));

    // ---- the readers ----

    [Fact]
    public void APackageReadsTheOwnerWithAndWithoutAVersion()
    {
        Assert.Equal("Serilog 4.0.1", ApplicationText.Package(new ApplicationPackage("Serilog", "4.0.1")));
        Assert.Equal("MediatR", ApplicationText.Package(new ApplicationPackage("MediatR", null)));
    }

    [Fact]
    public void APlaceLabelReadsTheOwnerWithAndWithoutAVersion()
    {
        Assert.Equal("tdd 2.4.86", WorkItemsText.PlaceLabel(new WorkPlace("tdd", "2.4.86", null)));
        Assert.Equal("prod", WorkItemsText.PlaceLabel(new WorkPlace("prod", null, null)));
    }

    [Fact]
    public void APullSummaryReadsTheOwnerWithAndWithoutAState()
    {
        Assert.Equal("#181 merged", WorkItemsText.PullSummary(Item(Pull(181, "merged"))));
        Assert.Equal("#182", WorkItemsText.PullSummary(Item(Pull(182, null))));
        Assert.Equal("#181 merged, #182", WorkItemsText.PullSummary(Item(Pull(181, "merged"), Pull(182, null))));
    }

    [Fact]
    public void TheReadersNoLongerRetypeTheTailRule()
    {
        var root = TestPaths.RepoRoot();
        var application = File.ReadAllText(Path.Combine(root, "src", "Dashboard", "Runtime", "ApplicationView.cs"));
        var work = File.ReadAllText(Path.Combine(root, "src", "Dashboard", "Work", "WorkItemsText.cs"));

        Assert.DoesNotContain("is { } version ?", application);
        Assert.DoesNotContain("is { } version ?", work);
        Assert.DoesNotContain("is { } state ? $\"{PullLabel", work);
        Assert.Contains("CardParts.WithTail(package.Name, package.Version)", application);
        Assert.Contains("CardParts.WithTail(place.Name, place.Version)", work);
    }
}
