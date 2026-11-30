using System.Net;

namespace Dashboard.Tests;

public class NodeProberReportReadTests
{
    private readonly SignallingTimeProvider _time = NodeProberMother.Time();

    // ---------------------------------------------------------------- the report reads: health detail whatever the status, telemetry on 2xx only

    [Fact]
    public async Task TheHealthDetailIsReadWhateverTheHttpStatus()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.ServiceUnavailable, NodeProberMother.HealthDetailJson));

        var detail = await NodeProberMother.Prober(handler, _time).ReadHealthDetailAsync(NodeProberMother.HealthDetail, CancellationToken.None);

        Assert.NotNull(detail);
        Assert.Equal(2, detail.Entries.Count);
        Assert.Equal(CheckState.Unhealthy, detail.Entries[0].State);
        Assert.Equal("DataAccess", detail.Entries[0].Name);
        Assert.Equal(CheckState.Healthy, detail.Entries[1].State);
    }

    [Fact]
    public async Task TheTelemetryIsNotReadOnANonSuccessStatus()
    {
        var handler = new StubHandler(_ => StubHandler.Answer(HttpStatusCode.ServiceUnavailable, NodeProberMother.TelemetryJson));

        Assert.Null(await NodeProberMother.Prober(handler, _time).ReadTelemetryAsync(NodeProberMother.Telemetry, CancellationToken.None));
    }
}
