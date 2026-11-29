using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The two hand-written object checks that <see cref="TopologyParser.ReadSystem"/> and
/// <see cref="TopologyParser.ReadDashboard"/> replaced with <see cref="JsonRead.Section"/> (#2432): a
/// <c>system</c> or <c>system.dashboard</c> that is not an object is skipped exactly as before, with no error.
/// </summary>
public class TopologySystemSectionTests
{
    [Theory]
    [InlineData("""{"system": [1, 2], "environments": []}""")]
    [InlineData("""{"system": "a word", "environments": []}""")]
    public void SystemThatIsNotAnObjectGivesDefaultSystemInfo(string json)
    {
        var result = TopologyParser.Parse(json);

        var system = result.Topology!.System;
        Assert.Equal("System", system.Name);
        Assert.Equal(string.Empty, system.Slug);
        Assert.Null(system.Repository);
        Assert.Null(system.Dashboard);
        Assert.DoesNotContain(result.Errors, error => error.StartsWith("system", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{"system": {"dashboard": "a word"}, "environments": []}""")]
    [InlineData("""{"system": {"dashboard": [1]}, "environments": []}""")]
    public void DashboardThatIsNotAnObjectGivesNullDashboard(string json)
    {
        var result = TopologyParser.Parse(json);

        Assert.Null(result.Topology!.System.Dashboard);
    }

    [Fact]
    public void DashboardObjectWithBuildPathAndNoNameGivesDefaultNameAndBuildPath()
    {
        var json = """
        {
          "system": {
            "dashboard": { "buildPath": "build.json" }
          },
          "environments": []
        }
        """;

        var result = TopologyParser.Parse(json);

        var dashboard = result.Topology!.System.Dashboard;
        Assert.NotNull(dashboard);
        Assert.Equal(DashboardInfo.DefaultName, dashboard!.Name);
        Assert.Equal("/build.json", dashboard.BuildPath);
    }

    [Fact]
    public void DashboardObjectWithoutBuildPathGivesNullDashboard()
    {
        var json = """
        {
          "system": {
            "dashboard": { "name": "my-dashboard" }
          },
          "environments": []
        }
        """;

        var result = TopologyParser.Parse(json);

        Assert.Null(result.Topology!.System.Dashboard);
    }
}
