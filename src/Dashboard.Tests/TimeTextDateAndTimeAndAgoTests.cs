namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.DateAndTimeAndAgo" /> is the one home of the "<c>date and time (how long ago)</c>" moment that
/// the resource-health tooltip and the hourly-report tooltip both say.
/// </summary>
public class TimeTextDateAndTimeAndAgoTests
{
    private static readonly TimeZoneInfo Central = TimeZoneInfo.CreateCustomTimeZone("Test Central", TimeSpan.FromHours(-5), "Test Central", "Test Central");

    private static readonly DateTimeOffset Then = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SaysJustNowWithinAMinute()
    {
        Assert.Equal("2026-10-04 17:00 -05:00 (just now)", TimeText.DateAndTimeAndAgo(Then, Then.AddSeconds(30), Central));
    }

    [Fact]
    public void SaysMinutesAgo()
    {
        Assert.Equal("2026-10-04 17:00 -05:00 (3 min ago)", TimeText.DateAndTimeAndAgo(Then, Then.AddMinutes(3), Central));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(300)]
    [InlineData(4000)]
    public void PairsDateAndTimeWithAgoInBrackets(int minutes)
    {
        var now = Then.AddMinutes(minutes);

        Assert.Equal($"{TimeText.DateAndTime(Then, Central)} ({TimeText.Ago(Then, now)})", TimeText.DateAndTimeAndAgo(Then, now, Central));
    }

    [Theory]
    [InlineData("src/Dashboard/Health/ResourceHealth.cs")]
    [InlineData("src/Dashboard/Health/ContainerAppReports.cs")]
    public void BothTooltipsReadTheOneOwner(string file)
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), file));

        Assert.Contains("TimeText.DateAndTimeAndAgo(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("HourlyReportWords.When", text, StringComparison.Ordinal);
        Assert.DoesNotContain("({TimeText.Ago(", text, StringComparison.Ordinal);
    }
}
