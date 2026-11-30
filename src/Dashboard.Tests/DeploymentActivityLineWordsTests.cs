namespace Dashboard.Tests;

/// <summary>
/// The five line words of <see cref="DeploymentActivity"/> that were inline, now named as private consts beside
/// <see cref="DeploymentActivity"/>'s existing named leads: the lead of the last ended line (<c>last: </c>), the
/// lead of the executing line (<c>deploying </c>), the tail of the queued line (<c> queued</c>), the lead before
/// the state word of an unknown state (<c>: </c>), and the lead before the age (<c>, </c>). Each is pinned
/// through the public <see cref="DeploymentActivity.OfNode"/> and <see cref="DeploymentActivity.OfEnvironment"/>,
/// the way <see cref="DeploymentActivityByLeadTests"/> reaches the named leads beside it.
/// </summary>
public class DeploymentActivityLineWordsTests
{
    /// <summary>Friday noon, UTC: the moment the page is asked.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    private static DeploymentsReport Parse(string deployments = "", string recent = "") =>
        DeploymentsReport.Parse($$"""{ "deployments": [ {{deployments}} ], "recent": [ {{recent}} ], "freezes": [ ], "missing": [] }""")!;

    /// <summary>An executing deployment without a <c>startedBy</c> says <c>deploying 2.4.44</c>: the line's
    /// lead is the word it leads with, nothing more.</summary>
    [Fact]
    public void AnExecutingDeploymentWithoutAStartedBySaysDeploying()
    {
        var report = Parse(deployments: """{ "project": "demo-ui", "environment": "prod", "release": "2.4.44", "state": "executing" }""");

        var line = Assert.Single(DeploymentActivity.OfNode(report, new DeploymentSubject("demo", "prod"), "ui", Now, Utc));

        Assert.Equal("deploying 2.4.44", line.Text);
    }

    /// <summary>A queued deployment with a <c>countsFrom</c> age says <c>2.4.44 queued, 3 min</c>, and without
    /// one it says <c>2.4.44 queued</c>: the tail is the word it ends with, and the age leads with its own word.</summary>
    [Theory]
    [InlineData("""{ "project": "demo-ui", "environment": "prod", "release": "2.4.44", "state": "queued", "since": "2026-10-09T11:57:00Z" }""", "2.4.44 queued, 3 min")]
    [InlineData("""{ "project": "demo-ui", "environment": "prod", "release": "2.4.44", "state": "queued" }""", "2.4.44 queued")]
    public void AQueuedDeploymentSaysItsTailAndItsAgeOrNot(string deployment, string expected)
    {
        var line = Assert.Single(DeploymentActivity.OfNode(Parse(deployments: deployment), new DeploymentSubject("demo", "prod"), "ui", Now, Utc));

        Assert.Equal(expected, line.Text);
    }

    /// <summary>A deployment in an unknown state says <c>2.4.44: paused</c>: the lead before the file's own state
    /// word is the word it leads with.</summary>
    [Theory]
    [InlineData("paused", "2.4.44: paused")]
    [InlineData("timed out", "2.4.44: timed out")]
    public void ADeploymentInAnUnknownStateSaysItsLeadBeforeTheStateWord(string state, string expected)
    {
        var line = Assert.Single(DeploymentActivity.OfNode(Parse($$"""{ "project": "demo-ui", "environment": "prod", "release": "2.4.44", "state": "{{state}}" }"""), new DeploymentSubject("demo", "prod"), "ui", Now, Utc));

        Assert.Equal(expected, line.Text);
    }

    /// <summary>The last ended deployment's line, under an environment's name, starts with <c>last: </c>: the lead
    /// is the word it leads with, and the rest is the sentence and the lead to who started it.</summary>
    [Theory]
    [InlineData("""{ "project": "demo-ui", "release": "2.4.43", "environment": "uat", "result": "succeeded", "finished": "2026-10-09T07:00:00Z", "startedBy": "ai-ops" }""", "last: demo-ui 2.4.43 reached uat 5 h ago, started by ai-ops")]
    [InlineData("""{ "project": "demo-ui", "release": "2.4.43", "environment": "uat", "result": "succeeded", "finished": "2026-10-09T07:00:00Z" }""", "last: demo-ui 2.4.43 reached uat 5 h ago")]
    public void TheLastEndedLineStartsWithTheLastLead(string recent, string expected)
    {
        var line = Assert.Single(DeploymentActivity.OfEnvironment(Parse(recent: recent), new DeploymentSubject("demo", "uat"), [], Now, Utc));

        Assert.Equal(expected, line.Text);
    }
}
