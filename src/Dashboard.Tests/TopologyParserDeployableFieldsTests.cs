using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// Every key of a deployable entry of <c>topology.json</c> is a named private const in <see cref="TopologyParser"/>.
/// This test pins each one to the <see cref="DeployableInfo"/> property it lands on, with every value distinct, so a
/// mistyped const (a key that reads as absent) breaks the test instead of failing silently on a default.
/// </summary>
public class TopologyParserDeployableFieldsTests
{
    [Fact]
    public void EveryKeyOfADeployableLandsOnItsProperty()
    {
        var deployable = Deployable("""
            { "name": "ui",
              "projectUrl": "https://octopus.example.net/app#/Spaces-42/projects/demo-ui",
              "frontDoor": "https://fd-ui.example.net/",
              "pinUrl": "https://raw.githubusercontent.com/example-org/demo/main/environments/tdd/kustomization.yaml",
              "pinHistoryUrl": "https://github.com/example-org/demo/commits/main/environments/tdd/kustomization.yaml",
              "healthPath": "/health/ui",
              "alivePath": "/alive/ui",
              "versionPath": "/version/ui",
              "telemetryPath": "/telemetry/ui",
              "trafficPaths": ["/ui/start", "/ui/report"],
              "healthDetailPath": "/health/ui/detailed" }
            """);

        Assert.Equal(new Uri("https://octopus.example.net/app#/Spaces-42/projects/demo-ui"), deployable.ProjectUrl);
        Assert.Equal(new Uri("https://fd-ui.example.net/"), deployable.FrontDoor);
        Assert.Equal(new Uri("https://raw.githubusercontent.com/example-org/demo/main/environments/tdd/kustomization.yaml"), deployable.PinUrl);
        Assert.Equal(new Uri("https://github.com/example-org/demo/commits/main/environments/tdd/kustomization.yaml"), deployable.PinHistoryUrl);
        Assert.Equal("/health/ui", deployable.HealthPath);
        Assert.Equal("/alive/ui", deployable.AlivePath);
        Assert.Equal("/version/ui", deployable.VersionPath);
        Assert.Equal("/telemetry/ui", deployable.TelemetryPath);
        Assert.Equal(["/ui/start", "/ui/report"], deployable.TrafficPaths);
        Assert.Equal("/health/ui/detailed", deployable.HealthDetailPath);
    }
}
