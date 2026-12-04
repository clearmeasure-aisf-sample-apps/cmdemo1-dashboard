namespace Dashboard.Tests;

/// <summary>
/// <see cref="TimeText.DateAndTimeAndAgo" /> is the one home of the dated moment with its age,
/// <c>2026-10-04 17:00 -05:00 (3 min ago)</c>, that the resource-health and hourly-report tooltips both show.
/// </summary>
public class TimeTextDateAndTimeAndAgoTests
{
    private static readonly TimeZoneInfo WestFive =
        TimeZoneInfo.CreateCustomTimeZone("west-five", TimeSpan.FromHours(-5), "West Five", "West Five");

    private static readonly DateTimeOffset Then = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SaysTheDateAndTimeThenJustNowInBracketsWithinAMinute()
    {
        Assert.Equal("2026-10-04 17:00 -05:00 (just now)", TimeText.DateAndTimeAndAgo(Then, Then.AddSeconds(30), WestFive));
    }

    [Fact]
    public void SaysTheDateAndTimeThenHowLongAgoInBrackets()
    {
        Assert.Equal("2026-10-04 17:00 -05:00 (3 min ago)", TimeText.DateAndTimeAndAgo(Then, Then.AddMinutes(3), WestFive));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(150)]
    [InlineData(3000)]
    public void IsTheDateAndTimeFollowedByTheAgoInBrackets(int minutes)
    {
        var now = Then.AddMinutes(minutes);

        Assert.Equal(
            $"{TimeText.DateAndTime(Then, WestFive)} ({TimeText.Ago(Then, now)})",
            TimeText.DateAndTimeAndAgo(Then, now, WestFive));
    }

    [Theory]
    [InlineData("ResourceHealth.cs")]
    [InlineData("ContainerAppReports.cs")]
    public void BothTooltipsReadTheOneOwner(string file)
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", file));

        Assert.Contains("TimeText.DateAndTimeAndAgo(", source);
        Assert.DoesNotContain("HourlyReportWords.When", source);
    }
}
