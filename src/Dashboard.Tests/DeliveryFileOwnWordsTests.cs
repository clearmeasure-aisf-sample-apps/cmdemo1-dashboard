namespace Dashboard.Tests;

/// <summary>
/// Every property name <c>DeliveryReport.Parse</c> reads is named by a private const on the record or class that
/// reads it: a full <c>delivery.json</c> through the public parse lands every word on its member, each with a
/// distinct value, so a rename in a const cannot silently blank a card line.
/// </summary>
public class DeliveryFileOwnWordsTests
{
    [Fact]
    public void EveryOwnWordLandsOnItsMember()
    {
        var report = DeliveryReport.Parse("""
            { "generated": "2026-10-07T01:00:00Z",
              "environments": [
                { "name": "prod",
                  "deployables": [
                    { "name": "ui",
                      "version": "2.4.15",
                      "deployedAt": "2026-10-04T20:30:00Z",
                      "signedOffBy": "pat.morgan",
                      "reason": "Looks right",
                      "commit": "abc1234",
                      "commitAt": "2026-10-04T18:00:00Z",
                      "leadTimeHours": 2.5,
                      "behindFirst": { "versions": 3, "days": 1.5 },
                      "deploymentsLast7Days": 12,
                      "failedLast7Days": 1,
                      "releaseUrl": "https://octopus.example.net/r/2.4.15",
                      "lastPersonSignOff": { "version": "2.4.15", "by": "jane.smith", "at": "2026-10-04T21:00:00Z", "reason": "Verified", "releaseUrl": "https://octopus.example.net/r/2.4.15" } } ],
                  "health": { "last24Hours": { "reports": 24, "healthy": 23 }, "last7Days": { "reports": 166, "healthy": 164 }, "lastFailure": "2026-10-06T16:13:00Z" } } ] }
            """)!;

        var environment = report.Environments.Single(candidate => candidate.Name == "prod");
        var entry = environment.Deployables.Single(candidate => candidate.Name == "ui");

        Assert.Equal(new DateTimeOffset(2026, 10, 4, 20, 30, 0, TimeSpan.Zero), entry.DeployedAt);
        Assert.Equal("pat.morgan", entry.SignedOffBy);
        Assert.Equal("abc1234", entry.Commit);
        Assert.Equal(new DateTimeOffset(2026, 10, 4, 18, 0, 0, TimeSpan.Zero), entry.CommitAt);
        Assert.Equal(2.5, entry.LeadTimeHours);
        Assert.Equal(3, entry.Behind!.Versions);
        Assert.Equal(1.5, entry.Behind.Days);
        Assert.Equal(12, entry.DeploymentsLast7Days);
        Assert.Equal(1, entry.FailedLast7Days);
        Assert.Equal("jane.smith", entry.LastPersonSignOff!.By);

        var health = report.HealthOf("prod")!;
        Assert.Equal(new DateTimeOffset(2026, 10, 6, 16, 13, 0, TimeSpan.Zero), health.LastFailure);
    }

    [Fact]
    public void FailoverOwnWordsLandOnTheirMembers()
    {
        var report = DeliveryReport.Parse("""
            { "environments": [ { "name": "prod", "deployables": [ { "name": "ui" } ] } ],
              "failover": { "environment": "uat", "at": "2026-10-04T05:00:00Z", "seconds": 44 } }
            """)!;

        Assert.Equal("uat", report.Failover!.Environment);
        Assert.Equal(44, report.Failover.Seconds);
    }
}
