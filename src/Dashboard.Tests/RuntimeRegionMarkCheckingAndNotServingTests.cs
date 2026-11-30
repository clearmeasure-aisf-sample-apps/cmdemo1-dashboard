using System.Reflection;
using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// #2417: the words of a region mark that is checking, or that is not serving, are the page's own words, owned by
/// <see cref="RuntimePayloadBuilder" /> and <see cref="RuntimeStateWords" /> - the checking word
/// <c>RuntimeStateWords.Checking</c> and the not-serving word <c>RuntimePayloadBuilder.NotServing</c> - so a
/// reword of either on the tiles is one edit, not two, and the region labels cannot drift from the tile lines that
/// say the same thing. These drive the whole builder, from the public <see cref="RuntimePayloadBuilder.Build" /> entry
/// point, over a manifest and an environment of one web app in one region each: one region whose app is still being
/// checked, and one whose app has failed its check and serves no traffic.
/// <para>
/// The checking word is a public const of <see cref="RuntimeStateMapping" />, so the test names it directly. The
/// not-serving word is an internal const of the builder, and the app declares no <c>InternalsVisibleTo</c>, so the
/// test reads it by reflection under its own name, the way <see cref="ContainerAppHealthyWordAgreementTests" /> and
/// <see cref="ClusterMonitorTrendUnitsTests" /> read their internal words.
/// </para>
/// </summary>
public class RuntimeRegionMarkCheckingAndNotServingTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    private static readonly Uri Page = new("http://localhost:5210/");
    private static readonly Uri AppUrl = new("https://app1.example.net");
    private const string RegionAlias = "region_primary";
    private const string NodeName = "app1";

    /// <summary>The builder's <c>NotServing</c> word, reached by reflection under its own name: an internal literal,
    /// not a public member of the builder's surface.</summary>
    private static string NotServingWord()
    {
        var field = typeof(RuntimePayloadBuilder).GetField("NotServing", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral);
        Assert.True(field.IsAssembly, "NotServing is internal, so the region mark's label can read it.");
        Assert.Null(typeof(RuntimePayloadBuilder).GetField("NotServing", BindingFlags.Public | BindingFlags.Static));
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>The not-serving word the region mark reads is the builder's own, and it has not drifted from the word
    /// it always was.</summary>
    [Fact]
    public void TheNotServingWordIsTheInternalConstantOfTheBuilder() =>
        Assert.Equal("not serving", NotServingWord());

    /// <summary>A region of one web app, the app at the address the environment checks, in the region the manifest names.</summary>
    private static RuntimeManifest Manifest() => new(
        "uat",
        [new RuntimeNode(NodeName, RuntimeNodeKind.WebApp, NodeName, AppUrl, RegionAlias: RegionAlias)],
        [new RuntimeRegion(RegionAlias, "westus3", ["primary"])],
        []);

    /// <summary>The environment that checks the one node the manifest names, at the address the node gives.</summary>
    private static EnvironmentStatus Environment()
    {
        var info = new EnvironmentInfo("uat", "nonprod",
        [
            new DeployableInfo(
                "ui",
                FrontDoor: null,
                new NodePath(DeployableInfo.DefaultHealthPath),
                new NodePath(DeployableInfo.DefaultAlivePath),
                new NodePath(DeployableInfo.DefaultVersionPath),
                [new NodeInfo(NodeName, "westus3", NodeInfo.PrimaryRole, AppUrl)]),
        ]);

        return new EnvironmentStatus(info);
    }

    private static RuntimeRegionMark RegionOf(RuntimePayload payload) => payload.Regions.Single(region => region.Alias == RegionAlias);

    /// <summary>A region whose web app is still being checked says the builder's checking word, and that word has not
    /// drifted from the word it always was.</summary>
    [Fact]
    public void ARegionWhoseWebAppIsStillBeingCheckedGetsTheCheckingLabelFromTheBuilder()
    {
        // A node nobody has checked yet is Pending, and a single Pending node serves no traffic: the region is checking.
        var payload = RuntimePayloadBuilder.Build(Manifest(), new RuntimePayloadBuilder.RuntimeUpdate(Environment(), Page, TimeZoneInfo.Utc));
        var mark = RegionOf(payload);

        Assert.Equal(RuntimeStateWords.Checking, mark.Label);
        Assert.Equal("checking", mark.Label);
        Assert.Equal(RegionState.Checking.Word(), mark.State);
    }

    /// <summary>A region whose web app has failed its check and serves no traffic says the builder's not-serving
    /// word, and that word has not drifted from the word it always was.</summary>
    [Fact]
    public void ARegionWhoseWebAppFailedAndServesNothingGetsTheNotServingLabelFromTheBuilder()
    {
        // A node the check reached and that answered no traffic is unreachable; a single unreachable node serves no
        // traffic, and no node is still being checked: the region is not serving.
        var environment = Environment();
        environment.Deployables[0].Nodes[0].Record(new ProbeResult(HealthState.Unreachable, null, null, Now, Detail: "No answer within 10 s."));

        var payload = RuntimePayloadBuilder.Build(Manifest(), new RuntimePayloadBuilder.RuntimeUpdate(environment, Page, TimeZoneInfo.Utc));
        var mark = RegionOf(payload);

        Assert.Equal(NotServingWord(), mark.Label);
        Assert.Equal("not serving", mark.Label);
        Assert.Equal(RegionState.Down.Word(), mark.State);
    }
}
