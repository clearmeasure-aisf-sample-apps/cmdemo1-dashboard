using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// Pins the words of a deployable's entry in <c>topology.json</c> that <see cref="TopologyParser"/> reads
/// (<see cref="TopologyParser.ReadDeployables" />): each word the reader names in a private constant lands on
/// the matching part of <see cref="DeployableInfo"/>. Every key is set to a distinct value here, so a mistyped
/// constant - or one that stops pointing at the key it names - would read as absent and fall back to its
/// default or null, and this file catches it.
/// </summary>
public class TopologyParserDeployableFieldsTests
{
    /// <summary>A deployable that names every one of the keys the reader reads, each with a value distinct from
    /// every other key and from the record's defaults: every key lands on its own part of the record.</summary>
    [Fact]
    public void EveryKeyOfADeployableLandsOnItsPartOfTheRecord()
    {
        var deployable = Deployable("""
            {
              "projectUrl": "https://octopus.example.net/app#/Spaces-1/projects/ui",
              "frontDoor": "https://fd.example.net/",
              "pinUrl": "https://raw.example.net/main/gitops/environments/tdd/ui/kustomization.yaml",
              "pinHistoryUrl": "https://github.example.net/main/commits/gitops/environments/tdd/ui/kustomization.yaml",
              "healthPath": "/health",
              "alivePath": "/live",
              "versionPath": "/version",
              "telemetryPath": "/_telemetry",
              "trafficPaths": [ "/", "/ui/workorders/summary" ],
              "healthDetailPath": "/_healthcheck/detailed",
              "nodes": [ { "url": "https://ui.tdd.example.net" } ]
            }
        """);

        Assert.Equal("https://octopus.example.net/app#/Spaces-1/projects/ui", deployable.ProjectUrl!.AbsoluteUri);
        Assert.Equal("https://fd.example.net/", deployable.FrontDoor!.AbsoluteUri);
        Assert.Equal("https://raw.example.net/main/gitops/environments/tdd/ui/kustomization.yaml", deployable.PinUrl!.AbsoluteUri);
        Assert.Equal(
            "https://github.example.net/main/commits/gitops/environments/tdd/ui/kustomization.yaml",
            deployable.PinHistoryUrl!.AbsoluteUri);
        Assert.Equal("/health", deployable.HealthPath);
        Assert.Equal("/live", deployable.AlivePath);
        Assert.Equal("/version", deployable.VersionPath);
        Assert.Equal("/_telemetry", deployable.TelemetryPath);
        Assert.Equal(["/", "/ui/workorders/summary"], deployable.TrafficPaths!);
        Assert.Equal("/_healthcheck/detailed", deployable.HealthDetailPath);
    }

    /// <summary>The refusal of a deployable key that is no address names the key by its place: the word the
    /// reader reads it by stands in the place the page prints, so a constant that stops pointing at that key
    /// would change the refusal and this pins it.</summary>
    [Fact]
    public void TheRefusalOfABadDeployableKeyNamesTheKeyByItsPlace()
    {
        Assert.Equal(
            ["environments[0].deployables[0].frontDoor: not an absolute http or https address."],
            InvalidDeployable("""{ "frontDoor": "not an address", "nodes": [ { "url": "https://ui.tdd.example.net" } ] }"""));
    }

    /// <summary>The section word of the list, the one <see cref="TopologyParser"/> reads the deployables under,
    /// stands in its place in the refusal of a list that is no array: the words of a mistyped constant would move
    /// the refusal and this pins it.</summary>
    [Fact]
    public void TheDeployablesSectionStandsInTheRefusalOfANoArrayList()
    {
        Assert.Equal(
            ["environments[0].deployables: not an array."],
            Errors("""{ "environments": [ { "name": "tdd", "deployables": {} } ] }"""));
    }
}
