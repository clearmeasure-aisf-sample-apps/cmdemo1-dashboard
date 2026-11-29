namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="DeploymentFreeze.Read" /> asks of the file, through <see cref="DeploymentsReport.Parse" />:
/// an entry that names every part reads into a freeze with every field set, an entry without a start reads
/// <see cref="DeploymentFreeze.From" /> as nothing, and an entry without the word the file says of its being in force
/// reads <see cref="DeploymentFreeze.Active" /> as false - each read by its own word of the file and not by any other
/// part of the entry.
/// </summary>
public class DeploymentFreezeReadWordsTests
{
    /// <summary>The file the reader makes of one entry of <c>freezes</c>.</summary>
    private static DeploymentsReport Read(string file) => DeploymentsReport.Parse(file)!;

    /// <summary>An entry with every word: the name, the start, the end, the file's word of its being in force, the
    /// environments and the projects - each landing on the part of the freeze it names.</summary>
    [Fact]
    public void AnEntryThatNamesEveryPartReadsIntoAFreezeWithEveryFieldSet()
    {
        var report = Read("""
            { "deployments": [],
              "freezes": [ { "name": "weekend", "from": "2026-10-10T19:00:00Z", "to": "2026-10-11T19:00:00Z", "active": true, "environments": [ "prod", "uat" ], "projects": [ "demo-ui" ] } ] }
            """);

        var freeze = Assert.Single(report.Freezes);

        Assert.Equal("weekend", freeze.Name);
        Assert.Equal(new DateTimeOffset(2026, 10, 10, 19, 0, 0, TimeSpan.Zero), freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 11, 19, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.True(freeze.Active);
        Assert.Equal(["prod", "uat"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>A start the file does not say is no start: <see cref="DeploymentFreeze.From" /> reads as nothing, and
    /// the end the file does say is still read, so the freeze stands with no start and its end - which is why the
    /// file's own word decides its being in force until the end.</summary>
    [Fact]
    public void AnEntryWithoutAStartReadsNoStart()
    {
        var report = Read("""
            { "deployments": [],
              "freezes": [ { "name": "weekend", "to": "2026-10-11T19:00:00Z", "active": false, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """);

        var freeze = Assert.Single(report.Freezes);

        Assert.Equal("weekend", freeze.Name);
        Assert.Null(freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 11, 19, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.False(freeze.Active);
        Assert.Equal(["prod"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>The word the file says of its being in force, absent, reads false: the freeze still stands with its
    /// start, its end and its names, and the reading asks the word once and not another part of the entry for it.</summary>
    [Fact]
    public void AnEntryWithoutTheWordOfItsBeingInForceReadsFalse()
    {
        var report = Read("""
            { "deployments": [],
              "freezes": [ { "name": "weekend", "from": "2026-10-10T19:00:00Z", "to": "2026-10-11T19:00:00Z", "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """);

        var freeze = Assert.Single(report.Freezes);

        Assert.Equal("weekend", freeze.Name);
        Assert.Equal(new DateTimeOffset(2026, 10, 10, 19, 0, 0, TimeSpan.Zero), freeze.From);
        Assert.Equal(new DateTimeOffset(2026, 10, 11, 19, 0, 0, TimeSpan.Zero), freeze.To);
        Assert.False(freeze.Active);
        Assert.Equal(["prod"], freeze.Environments);
        Assert.Equal(["demo-ui"], freeze.Projects);
    }

    /// <summary>What the reading refuses: an entry without a name, and an entry without a time it ends at - each left
    /// out of the list rather than read, while the other parts that are given are no reason to keep them.</summary>
    [Fact]
    public void AnEntryWithoutANameOrAEndIsLeftOut()
    {
        var noName = Read("""
            { "deployments": [],
              "freezes": [ { "from": "2026-10-10T19:00:00Z", "to": "2026-10-11T19:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """);

        Assert.Empty(noName.Freezes);

        var noEnd = Read("""
            { "deployments": [],
              "freezes": [ { "name": "weekend", "from": "2026-10-10T19:00:00Z", "active": true, "environments": [ "prod" ], "projects": [ "demo-ui" ] } ] }
            """);

        Assert.Empty(noEnd.Freezes);
    }
}
