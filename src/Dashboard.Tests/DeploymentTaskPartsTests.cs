using System.Text.Json;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DeploymentTaskParts" /> reads the parts an entry of <c>deployments</c> and an entry of <c>recent</c>
/// share - project, environment, release, the state word under the name its list gives, since, finished, url and
/// startedBy - once, so <see cref="Deployment" /> and <see cref="RecentDeployment" /> each state only their own rules.
/// </summary>
public class DeploymentTaskPartsTests
{
    private const string FullEntry =
        """{ "project": "demo-ui", "environment": "uat", "release": "2.4.43", "state": "Waiting", "result": "failed", "since": "2026-10-09T06:50:00Z", "finished": "2026-10-09T07:00:00Z", "url": "https://octopus.example.invalid/app#/Spaces-5", "startedBy": "ai-ops" }""";

    private static DeploymentTaskParts? Read(string entry, string stateWord)
    {
        using var document = JsonDocument.Parse(entry);
        return DeploymentTaskParts.Read(document.RootElement.Clone(), stateWord);
    }

    [Fact]
    public void ReadsEverySharedPartOfAnEntry()
    {
        var parts = Read(FullEntry, "state");

        Assert.NotNull(parts);
        Assert.Equal("demo-ui", parts.Project);
        Assert.Equal("uat", parts.Environment);
        Assert.Equal("2.4.43", parts.Release);
        Assert.Equal("Waiting", parts.Word);
        Assert.Equal(DeploymentState.Waiting, parts.Meant);
        Assert.Equal(new DateTimeOffset(2026, 10, 9, 6, 50, 0, TimeSpan.Zero), parts.Since);
        Assert.Equal(new DateTimeOffset(2026, 10, 9, 7, 0, 0, TimeSpan.Zero), parts.Finished);
        Assert.Equal(new Uri("https://octopus.example.invalid/app#/Spaces-5"), parts.Url);
        Assert.Equal("ai-ops", parts.StartedBy);
    }

    [Fact]
    public void ReadsTheStateWordUnderTheNameItsListGives()
    {
        var parts = Read(FullEntry, "result");

        Assert.NotNull(parts);
        Assert.Equal("failed", parts.Word);
        Assert.Equal(DeploymentState.Failed, parts.Meant);
    }

    [Theory]
    [InlineData("""{ "environment": "uat", "release": "1", "state": "queued" }""")]
    [InlineData("""{ "project": "demo-ui", "release": "1", "state": "queued" }""")]
    [InlineData("""{ "project": "demo-ui", "environment": "uat", "state": "queued" }""")]
    [InlineData("""{ "project": "demo-ui", "environment": "uat", "release": "1" }""")]
    [InlineData("""{ "project": "demo-ui", "environment": "uat", "release": "1", "result": "queued" }""")]
    public void AnEntryWithoutANameOrItsStateWordIsLeftOut(string entry)
    {
        Assert.Null(Read(entry, "state"));
    }

    [Fact]
    public void OptionalPartsAreNullWhereTheFileDoesNotGiveThem()
    {
        var parts = Read("""{ "project": "demo-ui", "environment": "uat", "release": "1", "state": "mystery" }""", "state");

        Assert.NotNull(parts);
        Assert.Equal(DeploymentState.Unknown, parts.Meant);
        Assert.Null(parts.Since);
        Assert.Null(parts.Finished);
        Assert.Null(parts.Url);
        Assert.Null(parts.StartedBy);
    }

    /// <summary>
    /// The one rule the two lists do not share, written down: a <c>deployments</c> entry without <c>finished</c> is
    /// kept (it is in flight), while a <c>recent</c> entry without one is left out (the list is ordered by its end).
    /// </summary>
    [Fact]
    public void OnlyARecentEntryRequiresATimeItEndedAt()
    {
        var report = DeploymentsReport.Parse(
            """{ "deployments": [ { "project": "demo-ui", "environment": "uat", "release": "1", "state": "executing" } ], "recent": [ { "project": "demo-ui", "environment": "uat", "release": "1", "result": "succeeded" } ] }""");

        Assert.NotNull(report);
        Assert.Single(report.Deployments);
        Assert.Empty(report.Recent);
    }
}
