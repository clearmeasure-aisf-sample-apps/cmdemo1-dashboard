using System.Reflection;
using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// #2466: the label of a region mark whose web apps are all missing from the topology is the sentence word for a state
/// not yet checked, owned by <see cref="HealthClassifier.NotCheckedWord" /> — the same single copy the tile and serving
/// sentences say through <see cref="HealthClassifier.Sentence(HealthState?)" />. Before this the region mark hand-typed
/// the literal "not checked", a second copy that could drift from the classifier's word on a reword of either.
/// <para>
/// These drive the whole builder, from the public <see cref="RuntimePayloadBuilder.Build" /> entry point, over a
/// manifest of one web app in one region and no environment at all: the topology has none of the manifest's web app, so
/// the region's web apps are all unknown and the mark is not checked.
/// </para>
/// <para>
/// <see cref="HealthClassifier.NotCheckedWord" /> is an internal const of the classifier, and the app declares no
/// <c>InternalsVisibleTo</c>, so the test reads it by reflection under its own name, the way
/// <see cref="RuntimeRegionMarkCheckingAndNotServingTests" /> reads the builder's internal words.
/// </para>
/// </summary>
public class RuntimeRegionMarkNotCheckedWordTests
{
    private static readonly Uri Page = new("http://localhost:5210/");
    private const string RegionAlias = "region_primary";
    private const string NodeName = "app1";

    /// <summary>The classifier's <c>NotCheckedWord</c>, reached by reflection under its own name: an internal literal,
    /// not a public member of the classifier's surface.</summary>
    private static string NotCheckedWord()
    {
        var field = typeof(HealthClassifier).GetField("NotCheckedWord", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral);
        Assert.True(field.IsAssembly, "NotCheckedWord is internal, so the region mark's label can read it.");
        Assert.Null(typeof(HealthClassifier).GetField("NotCheckedWord", BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>The not-checked word the region mark reads is the classifier's own, and it has not drifted from the
    /// word it always was.</summary>
    [Fact]
    public void TheNotCheckedWordIsTheInternalConstantOfTheClassifier() =>
        Assert.Equal("not checked", NotCheckedWord());

    /// <summary>A manifest of one web app in one region: the node's region is the one the manifest names.</summary>
    private static RuntimeManifest Manifest() => new(
        "uat",
        [new RuntimeNode(NodeName, RuntimeNodeKind.WebApp, NodeName, new Uri("https://app1.example.net"), RegionAlias: RegionAlias)],
        [new RuntimeRegion(RegionAlias, "westus3", ["primary"])],
        []);

    private static RuntimeRegionMark RegionOf(RuntimePayload payload) => payload.Regions.Single(region => region.Alias == RegionAlias);

    /// <summary>A region whose only web app the topology lacks says the classifier's not-checked word, read from the
    /// classifier under its own name, and that word has not drifted from the word it always was.</summary>
    [Fact]
    public void ARegionWhoseWebAppTheTopologyLacksGetsTheNotCheckedLabelFromTheClassifier()
    {
        // No environment at all: the topology has none of the manifest's web app, so the region's web apps are all
        // unknown and the mark is not checked.
        var payload = RuntimePayloadBuilder.Build(Manifest(), new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc));
        var mark = RegionOf(payload);

        Assert.Equal(NotCheckedWord(), mark.Label);
        Assert.Equal("not checked", mark.Label);
        Assert.Equal(RegionState.Neutral.Word(), mark.State);
    }

    /// <summary>The region's not-checked label equals the classifier's sentence for the unchecked state, so the region
    /// label and the tile wording cannot drift apart: a reword of the one word reaches both.</summary>
    [Fact]
    public void TheRegionNotCheckedLabelEqualsTheClassifierSentenceForTheUncheckedState()
    {
        var payload = RuntimePayloadBuilder.Build(Manifest(), new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc));
        var mark = RegionOf(payload);

        Assert.Equal(HealthClassifier.Sentence(HealthState.Pending), mark.Label);
    }
}
