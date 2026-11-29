using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// #2818: the short words under an arrow's number (an origin's three roles, the database's "app queries", a
/// dependency's "outgoing HTTP calls" and "not counted apart") have one home each in <c>RuntimeEdgeMarks</c>, beside
/// the counting words, and every arrow still says them word for word.
/// </summary>
public class RuntimeEdgeWordsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
    private static readonly Uri Page = new("http://localhost:5210/");

    private static readonly string[] Words =
    [
        "in the rotation, while healthy", "first, while healthy", "when priority 1 is down",
        "app queries", "outgoing HTTP calls", "not counted apart",
    ];

    private const string Topology = """
        { "environments": [ { "name": "prod", "deployables": [ {
            "name": "ui", "frontDoor": "https://fd-prod.example.net",
            "nodes": [
              { "name": "prod-west", "region": "westus3", "role": "primary", "url": "https://prod-west.example.net" },
              { "name": "prod-east", "region": "eastus2", "role": "primary", "url": "https://prod-east.example.net" },
              { "name": "prod-japan", "region": "japaneast", "role": "standby", "url": "https://prod-japan.example.net" } ] } ] } ] }
        """;

    /// <summary>Front Door in front of two primaries in rotation and a standby; west queries the database, east calls
    /// one dependency, and west calls two.</summary>
    private static readonly RuntimeManifest Manifest = Manifests.Of(
        "prod",
        [
            ManifestNodes.Browser(),
            ManifestNodes.FrontDoor("fd_ui", "fd-prod", "https://fd-prod.example.net", "ui"),
            ManifestNodes.WebApp("app_ui_west", "prod-west", "https://prod-west.example.net", "ui", "primary", "westus3", "region_west"),
            ManifestNodes.WebApp("app_ui_east", "prod-east", "https://prod-east.example.net", "ui", "primary", "eastus2", "region_east"),
            ManifestNodes.WebApp("app_ui_japan", "prod-japan", "https://prod-japan.example.net", "ui", "standby", "japaneast", "region_japan"),
            ManifestNodes.Database("sqldb", "sql-prod"),
            ManifestNodes.Dependency("api", "Weather API"),
            ManifestNodes.Dependency("maps", "Maps API"),
        ],
        [
            ManifestEdges.Between("browser", "fd_ui", RuntimeEdgeKind.Public),
            ManifestEdges.Between("fd_ui", "app_ui_west", RuntimeEdgeKind.Origin, 1),
            ManifestEdges.Between("fd_ui", "app_ui_east", RuntimeEdgeKind.Origin, 1),
            ManifestEdges.Between("fd_ui", "app_ui_japan", RuntimeEdgeKind.Origin, 2),
            ManifestEdges.Between("app_ui_west", "sqldb", RuntimeEdgeKind.Sql),
            ManifestEdges.ToDependency("app_ui_east", "api"),
            ManifestEdges.ToDependency("app_ui_west", "api"),
            ManifestEdges.ToDependency("app_ui_west", "maps"),
        ],
        [
            new RuntimeRegion("region_west", "westus3", ["primary"]),
            new RuntimeRegion("region_east", "eastus2", ["primary"]),
            new RuntimeRegion("region_japan", "japaneast", ["standby"]),
        ]);

    private static RuntimeEdgeMark Edge(RuntimePayload payload, string id) => payload.Edges.Single(edge => edge.Id == id);

    [Fact]
    public void EveryArrowSaysItsShortWordsAsBefore()
    {
        var prod = new EnvironmentStatus(TopologyParser.Parse(Topology).Topology!.Environments[0]);
        var ui = prod.Deployables[0];
        ui.FrontDoor!.Record(ProbeResults.Of(Healthy, "2.4.21", Now));
        foreach (var node in ui.Nodes)
        {
            node.Record(ProbeResults.Of(Healthy, "2.4.21", Now));
        }

        var rotation = RuntimePayloadBuilder.Build(Manifest, new RuntimePayloadBuilder.RuntimeUpdate(prod, Page, TimeZoneInfo.Utc));
        var unprobed = RuntimePayloadBuilder.Build(Manifest, new RuntimePayloadBuilder.RuntimeUpdate(null, Page, TimeZoneInfo.Utc));

        Assert.Equal("in the rotation, while healthy", Edge(rotation, "fd_ui-to-app_ui_west").Text);
        Assert.Equal("in the rotation, while healthy", Edge(rotation, "fd_ui-to-app_ui_east").Text);
        Assert.StartsWith("Front Door to app_ui_west, origin priority 1: in the rotation, while healthy. ", Edge(rotation, "fd_ui-to-app_ui_west").Title, StringComparison.Ordinal);
        Assert.Equal("when priority 1 is down", Edge(rotation, "fd_ui-to-app_ui_japan").Text);
        Assert.StartsWith("Front Door to app_ui_japan, origin priority 2: when priority 1 is down. ", Edge(rotation, "fd_ui-to-app_ui_japan").Title, StringComparison.Ordinal);
        Assert.Equal("first, while healthy", Edge(unprobed, "fd_ui-to-app_ui_west").Text);
        Assert.StartsWith("Front Door to app_ui_west, origin priority 1: first, while healthy. ", Edge(unprobed, "fd_ui-to-app_ui_west").Title, StringComparison.Ordinal);
        Assert.Equal("app queries", Edge(rotation, "app_ui_west-to-sqldb").Text);
        Assert.Equal("outgoing HTTP calls", Edge(rotation, ManifestEdges.Id("api", "app_ui_east")).Text);
        Assert.Equal("not counted apart", Edge(rotation, ManifestEdges.Id("api", "app_ui_west")).Text);
        Assert.Equal("not counted apart", Edge(rotation, ManifestEdges.Id("maps", "app_ui_west")).Text);
    }

    [Fact]
    public void EachShortWordIsWrittenOnceInTheEdgeMarks()
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(Path.Combine("Runtime", "RuntimeEdgeMarks.cs")));

        Assert.All(Words, word => Assert.Equal(1, MarkupGuards.CountOccurrences(source, $"\"{word}\"")));
        Assert.All(Words, word => Assert.Matches($@"private const string \w+ = ""{word}"";", source));
        Assert.DoesNotMatch(@"\n {8,}const ", source);
    }
}
