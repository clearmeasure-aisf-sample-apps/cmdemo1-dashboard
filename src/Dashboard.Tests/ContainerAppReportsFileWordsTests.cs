namespace Dashboard.Tests;

/// <summary>
/// The words of <c>delivery.json</c> that the container-app reports type by hand (<c>name</c> and <c>at</c>, shared
/// with <c>DeliveryEntry.Read</c> and <c>PersonSignOff.Read</c>): parsed through the public
/// <see cref="DeliveryReport.Parse" />, one environment carries a container app whose <c>name</c> and <c>last</c> (with
/// its <c>result</c> and <c>at</c>) differ from the deployable's <c>name</c> and <c>lastPersonSignOff.at</c>. Each part
/// must come out of its own level, so a rename of a word in one reader cannot silently blank the hourly line of
/// another.
/// </summary>
public class ContainerAppReportsFileWordsTests
{
    private const string Json = """
        {
          "environments": [
            {
              "name": "uat",
              "deployables": [
                {
                  "name": "ui",
                  "lastPersonSignOff": {
                    "version": "2.4.11",
                    "by": "pat.morgan",
                    "at": "2026-10-01T15:12:41Z"
                  }
                }
              ],
              "health": {
                "last24Hours": { "reports": 24, "healthy": 23 },
                "last7Days": { "reports": 168, "healthy": 160 },
                "containerApps": [
                  {
                    "name": "ui-container",
                    "last": { "result": "healthy", "at": "2026-10-04T06:00:00Z" },
                    "last24Hours": { "reports": 24, "healthy": 24 },
                    "last7Days": { "reports": 168, "healthy": 167 }
                  }
                ]
              }
            }
          ]
        }
        """;

    [Fact]
    public void EachWordComesOutOfItsOwnLevel()
    {
        var report = DeliveryReport.Parse(Json)!;
        var apps = report.ContainerAppsOf("uat")!;
        var app = apps[0];
        var last = app.Last!;

        Assert.Equal("ui-container", app.Name);
        Assert.Equal(HourlyCheck.Healthy, last.Result);
        Assert.Equal(new DateTimeOffset(2026, 10, 4, 6, 0, 0, TimeSpan.Zero), last.At);
        Assert.Equal((Reports: 24, Healthy: 24), (app.Last24Hours!.Reports, app.Last24Hours.Healthy));
        Assert.Equal((Reports: 168, Healthy: 167), (app.Last7Days!.Reports, app.Last7Days.Healthy));

        var ui = report.Find("uat", "ui")!;
        Assert.Equal("ui", ui.Name);
        Assert.Equal(new DateTimeOffset(2026, 10, 1, 15, 12, 41, TimeSpan.Zero), ui.LastPersonSignOff!.At);
    }
}
