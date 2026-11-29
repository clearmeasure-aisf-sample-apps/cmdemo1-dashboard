using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;
using Dashboard.Runtime;

namespace Dashboard.Tests;

/// <summary>
/// The pending badge word "Checking" is owned by <see cref="HealthClassifier" />'s <c>CheckingWord</c> (#2423): the
/// cluster card's pending label, the AKS service card's pending label, and the runtime diagram's waiting tile all
/// read it from there, so a rewording in one place cannot silently split the page's vocabulary. The healthy and
/// unhealthy cluster card labels read <c>HealthyWord</c> and <c>UnhealthyWord</c> the same way.
/// <para>
/// The constants are internal and the app declares no <c>InternalsVisibleTo</c>, so the owner's words are reached by
/// reflection under their own names, in the style of <c>BadgeWordOwnershipTests</c>; the agreement is pinned through
/// the public behaviour of the cluster card and the waiting tile.
/// </para>
/// </summary>
public class CheckingWordOwnerTests
{
    /// <summary><see cref="HealthClassifier" />'s <paramref name="name" />: its accessibility and value, reached by reflection.</summary>
    private static string ClassifierWord(string name)
    {
        var field = typeof(HealthClassifier).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        Assert.True(field!.IsAssembly, $"{name} is internal, so the cluster card and the waiting tile can read it.");
        Assert.True(field.IsLiteral, $"{name} is a const.");
        return (string)(field.GetRawConstantValue()!);
    }

    [Fact]
    public void AClusterStillWaitingOnItsStatusFileSaysTheOwnersPendingWord()
    {
        var assessment = ClusterAssessment.Live(
            new SourceReading<ClusterStatus>(SourceState.Pending),
            null,
            ClusterFixture.Now,
            ClusterFixture.Utc);

        Assert.Equal(ClassifierWord("CheckingWord"), assessment.Label);
        Assert.Equal(ClusterState.Checking, assessment.State);
    }

    [Fact]
    public void TheAksServiceCardStillWaitingOnItsFactsSaysTheOwnersPendingWord()
    {
        var assessment = ClusterAssessment.Service(new SourceReading<AksService>(SourceState.Pending));

        Assert.Equal(ClassifierWord("CheckingWord"), assessment.Label);
        Assert.Equal(ClusterState.Checking, assessment.State);
    }

    [Fact]
    public void AWaitingRuntimeTileSaysTheOwnersPendingWord()
    {
        // A tdd environment with no checks recorded yet: every target is HealthState.Pending, so the database
        // tile waits.
        var topology = TopologyParser.Parse(WebAppDiagram.Topology).Topology!;
        var environment = new EnvironmentStatus(topology.Environments.Single(env => env.Name == "tdd"));
        var manifest = RuntimeManifestParser.ParseManifest(WebAppDiagram.Sample("tdd.json")).Value!;

        var payload = RuntimePayloadBuilder.Build(manifest, new RuntimePayloadBuilder.RuntimeUpdate(environment, new Uri("http://localhost:5210/"), TimeZoneInfo.Utc));
        var tile = payload.Nodes.Single(t => t.Alias == "sqldb");

        Assert.Equal(ClassifierWord("CheckingWord"), tile.Label);
        Assert.Equal(TileState.Checking.Word(), tile.State);
    }

    [Fact]
    public void AHealthyClusterCardSaysTheOwnersHealthyWord()
    {
        var status = ClusterFixture.Status(
            null,
            ClusterFixture.Space("apps", ClusterFixture.Pod("ui")));

        var assessment = ClusterAssessment.Live(ClusterFixture.Read(status), null, ClusterFixture.Now, ClusterFixture.Utc);

        Assert.Equal(ClassifierWord("HealthyWord"), assessment.Label);
        Assert.Equal(ClusterState.Healthy, assessment.State);
    }

    [Fact]
    public void AnUnhealthyClusterCardSaysTheOwnersUnhealthyWord()
    {
        var status = ClusterFixture.Status(
            [ClusterFixture.Node(ready: false)],
            ClusterFixture.Space("apps", ClusterFixture.Pod("ui")));

        var assessment = ClusterAssessment.Live(ClusterFixture.Read(status), null, ClusterFixture.Now, ClusterFixture.Utc);

        Assert.Equal(ClassifierWord("UnhealthyWord"), assessment.Label);
        Assert.Equal(ClusterState.Unhealthy, assessment.State);
    }
}
