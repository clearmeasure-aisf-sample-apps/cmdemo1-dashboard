namespace Dashboard.Tests;

/// <summary>
/// The one shape of a deployment tooltip's sentence with its aside in brackets, <see cref="DeploymentText.WithAside"/>
/// (#3253): its words, and that the mark's title and the in-flight activity line's title both read it.
/// </summary>
public class DeploymentTextWithAsideTests
{
    /// <summary>Friday noon, UTC.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheAsideFollowsTheSentenceInBrackets() =>
        Assert.Equal("deploying x 1.0 to uat (3 min so far)", DeploymentText.WithAside("deploying x 1.0 to uat", "3 min so far"));

    [Fact]
    public void TheTitleOfAMarkInFlightIsItsSentenceWithHowLongSoFarAsItsAside()
    {
        var mark = new DeploymentMark("demo-ui", "ui", "uat", "2.4.43", DeploymentState.Executing, "deploying demo-ui 2.4.43 to uat", 3, null, InFlight: true, OfSystem: false);

        Assert.Equal(DeploymentText.WithAside(mark.Sentence, DeploymentText.SoFar(3)), DeploymentText.Title(mark));
        Assert.Equal("deploying demo-ui 2.4.43 to uat (3 min so far)", DeploymentText.Title(mark));
    }

    [Fact]
    public void TheTitleOfAnActivityLineInFlightIsItsSentenceWithTheDetailAsItsAside()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [
                { "project": "demo-ui", "environment": "uat", "release": "2.4.44", "state": "executing", "since": "2026-10-09T11:57:00Z", "startedBy": "ai-ops" } ],
              "recent": [], "freezes": [], "missing": [] }
            """)!;
        var deployment = Assert.Single(report.Deployments);
        var detail = DeploymentText.Detail(deployment, Now);
        Assert.NotNull(detail);

        var line = Assert.Single(DeploymentActivity.OfNode(report, new DeploymentSubject("demo", "uat"), "ui", Now, TimeZoneInfo.Utc));

        Assert.Equal(DeploymentText.WithAside(DeploymentText.Sentence(deployment, Now), detail), line.Title);
        Assert.Equal("deploying demo-ui 2.4.44 to uat (started by ai-ops)", line.Title);
    }
}
