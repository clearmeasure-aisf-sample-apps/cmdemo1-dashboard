namespace Dashboard.Tests;

/// <summary>
/// The words a freeze entry of the deployments file reads through (<see cref="DeploymentFreeze.Read"/>): the two
/// words an entry must have, the name and an end, and the four the file may leave out, the start, the flag that
/// says it was in force, the environments and the projects it covers - each standing on the field the reading
/// names it to. An entry without an end is left out, and an entry without the flag says it is not in force.
/// </summary>
public class DeploymentFreezeReadWordsTests
{
    /// <summary>The moment a freeze without a start is asked about, so the flag's falling back is the only thing
    /// that decides it: Friday noon, UTC.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    /// <summary>An entry that gives the six words of a freeze entry, in the file's letters.</summary>
    [Fact]
    public void AnEntryWithAllSixWordsStandsOnItsSixFields()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [], "recent": [], "missing": [],
              "freezes": [ { "name": "prod weekend", "from": "2026-10-09T12:00:00Z", "to": "2026-10-12T00:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """)!;

        var freeze = Assert.Single(report.Freezes);

        Assert.Equal("prod weekend", freeze.Name);
        Assert.Equal(new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.Zero), freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 12, 0, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.True(freeze.Active);
        Assert.Equal(["prod"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>The end is the one of the two words an entry must have: an entry that names nothing where it ends
    /// is left out, whatever its other five words are.</summary>
    [Fact]
    public void AnEntryWithoutAnEndIsLeftOut()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [], "recent": [], "missing": [],
              "freezes": [ { "name": "no end", "from": "2026-10-09T12:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """)!;

        Assert.Empty(report.Freezes);
    }

    /// <summary>The flag is the one of the four words the file may leave out: an entry that gives it no word reads
    /// as not in force, and its start, end and lists stand as the file gives them.</summary>
    [Fact]
    public void AnEntryWithoutTheFilesOwnWordReadsAsNotActive()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [], "recent": [], "missing": [],
              "freezes": [ { "name": "no word", "from": "2026-10-09T12:00:00Z", "to": "2026-10-12T00:00:00Z", "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """)!;

        var freeze = Assert.Single(report.Freezes);

        Assert.False(freeze.Active);
        Assert.Equal(new DateTimeOffset(2026, 10, 9, 12, 0, 0, TimeSpan.Zero), freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 12, 0, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.Equal(["prod"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>The start is the one of the four words the file may leave out: an entry that gives it no word reads
    /// as having no start, and its name, end and lists stand as the file gives them.</summary>
    [Fact]
    public void AnEntryWithoutAStartReadsNoStart()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [], "recent": [], "missing": [],
              "freezes": [ { "name": "no start", "to": "2026-10-12T00:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """)!;

        var freeze = Assert.Single(report.Freezes);

        Assert.Equal("no start", freeze.Name);
        Assert.Null(freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 12, 0, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.True(freeze.Active);
        Assert.Equal(["prod"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>The name is the other of the two words an entry must have: an entry that names nothing where it is
    /// called is left out, whatever its other five words are.</summary>
    [Fact]
    public void AnEntryWithoutANameIsLeftOut()
    {
        var report = DeploymentsReport.Parse("""
            { "deployments": [], "recent": [], "missing": [],
              "freezes": [ { "from": "2026-10-09T12:00:00Z", "to": "2026-10-12T00:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """)!;

        Assert.Empty(report.Freezes);
    }
}
