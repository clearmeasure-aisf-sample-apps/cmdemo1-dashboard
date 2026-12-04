namespace Dashboard.Tests;

/// <summary>
/// A deployment tooltip's "sentence (aside)" shape has one owner, <see cref="DeploymentText.WithAside"/>, that the mark's
/// title and the in-flight activity line's title both read (#3253).
/// </summary>
public class DeploymentTextWithAsideTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);
    private static readonly string[] Ui = ["ui"];
    private static readonly DeploymentSubject Uat = new("demo", "uat");

    private const string Sample = """
        { "generated": "2026-10-09T11:58:00Z", "system": "demo",
          "deployments": [
            { "project": "demo-ui", "environment": "uat", "release": "2.4.44", "state": "executing", "since": "2026-10-09T11:57:00Z", "startedBy": "ai-ops" } ],
          "recent": [], "freezes": [], "missing": [] }
        """;

    private static readonly DeploymentsReport Report = DeploymentsReport.Parse(Sample)!;

    [Fact]
    public void WithAsidePutsTheAsideInBracketsAfterTheSentence() =>
        Assert.Equal("deploying x 1.0 to uat (3 min so far)", DeploymentText.WithAside("deploying x 1.0 to uat", "3 min so far"));

    [Fact]
    public void TheTitleOfAMarkInFlightReadsWithAside()
    {
        var mark = Assert.Single(Report.Marks(Uat, Ui, Now));
        Assert.True(mark.InFlight);
        var minutes = Assert.IsType<int>(mark.Minutes);

        var detail = Assert.IsType<string>(mark.Detail);

        Assert.Equal($"{DeploymentText.WithAside(mark.Sentence, DeploymentText.SoFar(minutes))}\n{detail}", DeploymentText.Title(mark));
        Assert.Equal(DeploymentText.WithAside(mark.Sentence, DeploymentText.SoFar(minutes)), DeploymentText.Title(mark with { Detail = null }));
    }

    [Fact]
    public void TheTitleOfAnInFlightActivityLineWithADetailReadsWithAside()
    {
        var deployment = Assert.Single(Report.Deployments);
        var detail = DeploymentText.Detail(deployment, Now);
        Assert.NotNull(detail);

        var line = Assert.Single(DeploymentActivity.OfNode(Report, Uat, "ui", Now, TimeZoneInfo.Utc));

        Assert.Equal(DeploymentText.WithAside(DeploymentText.Sentence(deployment, Now), detail), line.Title);
        Assert.Equal("deploying demo-ui 2.4.44 to uat (started by ai-ops)", line.Title);
    }
}
