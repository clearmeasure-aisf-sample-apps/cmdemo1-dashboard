namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="DeploymentText.Detail" /> says beyond a state's sentence, pinned from the outside: the
/// waiting clause that names who is responsible and the age of the ask, the started-by clause, and the single
/// <c>StartedByWords</c> const that both this class and <see cref="DeploymentActivity" /> build their phrases from.
/// The app declares no <c>InternalsVisibleTo</c>, so the internal const is reached by reflection.
/// </summary>
public class DeploymentTextDetailWordsTests
{
    /// <summary>Friday noon, UTC: the moment the page is asked.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    /// <summary>A waiting deployment with a responsible person, a <c>Since</c> two hours before <c>Now</c>, and a
    /// <c>StartedBy</c> of <c>ai-ops</c>.</summary>
    private static Deployment WaitingWithAll() =>
        Deployments.InState(
            DeploymentState.Waiting,
            since: Now.AddMinutes(-5),
            stateText: "waiting",
            release: "2.4.43",
            startedBy: "ai-ops",
            waitsFor: new DeploymentWait(DeploymentWait.SignOff, null, Now.AddHours(-2), "cmdemo2 approvers"));

    /// <summary>
    /// A waiting deployment that has a responsible person, a <c>Since</c> and a <c>StartedBy</c> says all three
    /// clauses in order, joined with <c>"; "</c>: the question is with the responsible person, the age of the ask,
    /// and the account that started the task.
    /// </summary>
    [Fact]
    public void AWaitingDeploymentWithResponsibleSinceAndStartedBySaysAllThreeClauses()
    {
        var deployment = WaitingWithAll();

        Assert.Equal(
            "the sign-off is with cmdemo2 approvers; asked 2 h ago; started by ai-ops",
            DeploymentText.Detail(deployment, Now));
    }

    /// <summary>
    /// A deployment that is not waiting but has a <c>StartedBy</c> says only the started-by clause:
    /// <c>started by ai-ops</c>.
    /// </summary>
    [Fact]
    public void ADeploymentWithOnlyStartedBySaysOnlyTheStartedByClause()
    {
        var deployment = Deployments.InState(
            DeploymentState.Executing,
            since: Now.AddMinutes(-3),
            stateText: "executing",
            release: "2.4.43",
            startedBy: "ai-ops");

        Assert.Equal("started by ai-ops", DeploymentText.Detail(deployment, Now));
    }

    /// <summary>
    /// <see cref="DeploymentText.StartedByWords" /> is the single home of the phrase <c>started by</c> with its
    /// trailing space: the app declares no <c>InternalsVisibleTo</c>, so the const is reached by reflection and
    /// pinned by its name and value.
    /// </summary>
    [Fact]
    public void StartedByWordsIsNamedOnceInDeploymentText()
    {
        var field = typeof(DeploymentText).GetField("StartedByWords", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral);
        Assert.Equal("started by ", field.GetValue(null));
    }

    /// <summary>
    /// The last ended deployment's tooltip in <see cref="DeploymentActivity" /> still says <c>, started by ai-ops.</c>:
    /// the <c>StartedByLead</c> is the comma lead plus <see cref="DeploymentText.StartedByWords"/>, and its value is
    /// exactly <c>, started by </c>.
    /// </summary>
    [Fact]
    public void TheLastDeploymentTooltipStillContainsCommaStartedBy()
    {
        var report = DeploymentsReport.Parse($$"""{ "deployments": [  ], "recent": [ { "project": "demo-ui", "release": "2.4.43", "environment": "uat", "result": "succeeded", "finished": "2026-10-09T07:00:00Z", "startedBy": "ai-ops" } ], "freezes": [ ], "missing": [] }""")!;

        var line = Assert.Single(DeploymentActivity.OfEnvironment(report, new DeploymentSubject(ActivityLines.Slug, "uat"), [], Now, Utc));

        Assert.Contains(", started by ai-ops.", line.Title);
    }
}
