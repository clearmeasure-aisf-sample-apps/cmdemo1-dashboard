namespace Dashboard.Tests;

/// <summary>
/// The one owner of a deployment tooltip's <c>&lt;sentence&gt; (&lt;aside&gt;)</c> shape,
/// <see cref="DeploymentText.WithAside"/> (#3253): its words, and that both the mark's title
/// (<see cref="DeploymentText.Title(DeploymentMark)"/>) and the in-flight activity line's title of
/// <see cref="DeploymentActivity"/> read it.
/// </summary>
public class DeploymentTextWithAsideTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);
    private static readonly string[] Ui = ["ui"];
    private const string Slug = "demo";

    private static DeploymentsReport Executing(string more = "") =>
        DeploymentsReport.Parse($$"""
            { "deployments": [
                { "project": "demo-ui", "environment": "uat", "release": "2.4.44", "state": "executing", "since": "2026-10-09T11:57:00Z"{{more}}, "url": "https://octopus.example.net/app#/Spaces-356/tasks/ServerTasks-4" } ],
              "recent": [], "freezes": [], "missing": [] }
            """)!;

    [Fact]
    public void WithAsideFollowsTheSentenceWithItsAsideInBrackets()
    {
        Assert.Equal("deploying x 1.0 to uat (3 min so far)", DeploymentText.WithAside("deploying x 1.0 to uat", "3 min so far"));
    }

    [Fact]
    public void TheTitleOfAMarkInFlightIsItsSentenceWithHowLongSoFarAsTheAside()
    {
        var mark = Assert.Single(Executing().Marks(new DeploymentSubject(Slug, "uat"), Ui, Now));
        var minutes = Assert.IsType<int>(mark.Minutes);

        Assert.True(mark.InFlight);
        Assert.Null(mark.Detail);
        Assert.Equal(DeploymentText.WithAside(mark.Sentence, DeploymentText.SoFar(minutes)), DeploymentText.Title(mark));
        Assert.Equal("deploying demo-ui 2.4.44 to uat (3 min so far)", DeploymentText.Title(mark));
    }

    [Fact]
    public void TheInFlightActivityTitleIsItsSentenceWithTheDetailAsTheAside()
    {
        var report = Executing(""", "startedBy": "ai-ops" """);
        var deployment = Assert.Single(report.Deployments);
        var line = Assert.Single(DeploymentActivity.OfNode(report, new DeploymentSubject(Slug, "uat"), "ui", Now, TimeZoneInfo.Utc));
        var detail = DeploymentText.Detail(deployment, Now);

        Assert.NotNull(detail);
        Assert.Equal(ActivityKind.Deploying, line.Kind);
        Assert.Equal(DeploymentText.WithAside(DeploymentText.Sentence(deployment, Now), detail), line.Title);
    }
}
