namespace Dashboard.Tests;

/// <summary>
/// Every multi-word hash is written by one rule (#3260): its segments in order, joined by the segment separator.
/// The join neither escapes nor trims a segment, so an environment whose own name holds a slash is written as is.
/// </summary>
public sealed class ViewAddressHashJoinTests
{
    [Theory]
    [InlineData("a/b", false, "web", "runtime/a/b/app/web")]
    [InlineData("a/b", true, null, "runtime/a/b/database")]
    [InlineData("a/b", false, null, "runtime/a/b")]
    [InlineData("uat", false, "web", "runtime/uat/app/web")]
    public void RuntimeHashJoinsItsSegmentsWithoutEscaping(string environment, bool database, string? application, string expected)
    {
        var hash = new ViewAddress(DashboardView.Runtime, environment, database, application).ToHash();

        Assert.Equal(expected, hash);
    }

    [Theory]
    [InlineData(WorkAudience.Bot, "work-items/bot")]
    [InlineData(WorkAudience.Team, "work-items/team")]
    [InlineData(WorkAudience.All, "work-items")]
    public void WorkItemsHashJoinsItsWordAndFilterSegment(WorkAudience audience, string expected)
    {
        var hash = new ViewAddress(DashboardView.WorkItems, Audience: audience).ToHash();

        Assert.Equal(expected, hash);
    }
}
