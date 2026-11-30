using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="ClusterText" />, <see cref="WorkItemsText" /> and <see cref="ApplicationText" /> read their comma list
/// separator from the owner <c>CardParts.PartSeparator</c> instead of keeping their own quoted literal, so the cluster
/// list lines, the work list lines and the runtime list lines never drift from the card line. The app declares
/// <c>InternalsVisibleTo</c>, so the internal owner is referenced directly; the private consts on the readers are
/// pinned by reflection, the way <see cref="CardPartsListSeparatorReadersTests" /> pins its aliases.
/// </summary>
public class CardPartsOtherListSeparatorReadersTests
{
    private static FieldInfo ListSeparatorOf(Type type) =>
        type.GetField("ListSeparator", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string folder, string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", folder, fileName));

    // ---------------------------------------------------------------- the aliases

    /// <summary>Each reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Theory]
    [InlineData(typeof(ClusterText))]
    [InlineData(typeof(WorkItemsText))]
    [InlineData(typeof(ApplicationText))]
    public void TheReaderAliasesTheOwner(Type reader)
    {
        var field = ListSeparatorOf(reader);

        Assert.True(field.IsLiteral, $"{reader.Name}.ListSeparator is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>
    /// A pool whose Azure power and provisioning states are both named, <c>Running, Succeeded</c>, joined by the
    /// owner's separator.
    /// </summary>
    [Fact]
    public void ThePoolStateJoinsOnTheOwnerSeparator()
    {
        var pool = new AksPool("nodepool1", "System", 3, "Standard_D4as_v6", 32, "Running", "Succeeded", "1.31");

        Assert.Equal("Running, Succeeded", ClusterText.PoolState(pool));
    }

    /// <summary>
    /// Two pull requests, <c>#181 merged, #182 open</c>, joined by the owner's separator.
    /// </summary>
    [Fact]
    public void ThePullListJoinsOnTheOwnerSeparator()
    {
        var pulls = new[]
        {
            new WorkPullRequest(181, null, "merged", null, null),
            new WorkPullRequest(182, null, "open", null, null)
        };
        var item = new WorkItem(new WorkItemIdentity(490, "Pin the board", null, null, "Review"), [], null, null, [], pulls, null, WorkItemEnvironments.None, null);

        Assert.Equal("#181 merged, #182 open", WorkItemsText.PullSummary(item));
    }

    /// <summary>
    /// Two packages of an assembly, <c>Serilog 4.0.1, MediatR 13.0.0</c>, joined by the owner's separator.
    /// </summary>
    [Fact]
    public void ThePackageListJoinsOnTheOwnerSeparator()
    {
        var assembly = new ApplicationAssembly(
            "Ui.Server",
            true,
            [],
            [new ApplicationPackage("Serilog", "4.0.1"), new ApplicationPackage("MediatR", "13.0.0")]);

        Assert.Equal("Serilog 4.0.1, MediatR 13.0.0", ApplicationText.Packages(assembly));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>Each reader's source names the owner and holds no quoted <c>", "</c> const literal.</summary>
    [Theory]
    [InlineData("Cluster", "ClusterText.cs")]
    [InlineData("Work", "WorkItemsText.cs")]
    [InlineData("Runtime", "ApplicationView.cs")]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral(string folder, string fileName)
    {
        var source = Source(folder, fileName);

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("const string ListSeparator = \", \"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("= \", \";", source, StringComparison.Ordinal);
    }
}
