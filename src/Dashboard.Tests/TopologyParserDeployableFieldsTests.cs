using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// The words of a deployable entry: each one of the keys <c>TopologyParser</c> names for a deployable lands on the
/// <see cref="DeployableInfo" /> property that carries it, and a mistyped const is a typo that reads as absent -
/// this read proves the file's words and the properties stand in the same place.
/// </summary>
public class TopologyParserDeployableFieldsTests
{
    /// <summary>A deployable that names every key of the entry, each value distinct, proves each key lands on its property.</summary>
    [Fact]
    public void EveryKeyOfADeployableLandsOnItsProperty()
    {
        var deployable = Deployable("""
            { "name": "ui",
              "projectUrl": "https://octopus.example.net/app#/Spaces-1/projects/ui",
              "frontDoor": "https://fd.example.net/",
              "pinUrl": "https://raw.example.net/org/demo-system/main/gitops/environments/tdd/ui/kustomization.yaml",
              "pinHistoryUrl": "https://github.example.net/org/demo-system/commits/main/gitops/environments/tdd/ui/kustomization.yaml",
              "healthPath": "/health",
              "alivePath": "/alive",
              "versionPath": "/version",
              "telemetryPath": "/_telemetry",
              "trafficPaths": [ "/traffic/one", "/traffic/two" ],
              "healthDetailPath": "/healthcheck/detailed" }
            """);

        Assert.Equal("ui", deployable.Name);
        Assert.Equal("https://octopus.example.net/app#/Spaces-1/projects/ui", deployable.ProjectUrl?.AbsoluteUri);
        Assert.Equal("https://fd.example.net/", deployable.FrontDoor?.AbsoluteUri);
        Assert.Equal("https://raw.example.net/org/demo-system/main/gitops/environments/tdd/ui/kustomization.yaml", deployable.PinUrl?.AbsoluteUri);
        Assert.Equal("https://github.example.net/org/demo-system/commits/main/gitops/environments/tdd/ui/kustomization.yaml", deployable.PinHistoryUrl?.AbsoluteUri);
        Assert.Equal("/health", deployable.HealthPath);
        Assert.Equal("/alive", deployable.AlivePath);
        Assert.Equal("/version", deployable.VersionPath);
        Assert.Equal("/_telemetry", deployable.TelemetryPath);
        Assert.Equal(["/traffic/one", "/traffic/two"], deployable.TrafficPaths);
        Assert.Equal("/healthcheck/detailed", deployable.HealthDetailPath);
    }

    /// <summary>A key the parser no longer knows is absent, not an error: the field reads as absent and falls back to its default.</summary>
    [Fact]
    public void AKeyTheParserDoesNotKnowFallsBackToItsDefault()
    {
        var read = Deployable("""{ "name": "ui", "projectURL": "https://octopus.example.net/app" }""");

        Assert.Null(read.ProjectUrl);
    }
}
