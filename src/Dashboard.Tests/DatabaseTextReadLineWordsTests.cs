namespace Dashboard.Tests;

/// <summary>
/// The two arms of <see cref="DatabaseText.ReadLine"/> share one lead: the deployment's line is the live file's line,
/// for the same moment, with the last-deployment tail after it. Pins that the lead cannot drift between the arms.
/// </summary>
public sealed class DatabaseTextReadLineWordsTests
{
    private static readonly DateTimeOffset Moment = new(2026, 10, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Moment.AddHours(2);

    [Fact]
    public void DeploymentLineIsLiveLineWithTheLastDeploymentTail()
    {
        var manifest = DatabaseParser.ParseManifest("""{ "environment": "tdd", "database": "db", "readAt": "2026-10-12T10:00:00Z", "tables": [] }""").Value!;
        var noReadAt = DatabaseParser.ParseManifest("""{ "environment": "tdd", "database": "db", "tables": [] }""").Value!;
        var live = DatabaseParser.ParseLive("""{ "generated": "2026-10-12T10:00:00Z", "database": "db", "tables": [], "truncated": false }""")!;

        var fromLive = DatabaseText.ReadLine(noReadAt, live, Now);
        var fromDeployment = DatabaseText.ReadLine(manifest, null, Now);

        Assert.Equal("Schema read 2 h ago", fromLive);
        Assert.Equal(fromLive + " (at the environment's last deployment)", fromDeployment);
    }
}
