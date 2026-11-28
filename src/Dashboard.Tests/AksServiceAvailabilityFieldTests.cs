using Dashboard.Cluster;

namespace Dashboard.Tests;

/// <summary>
/// The <c>availability</c> section word is owned by a single private const in <see cref="AksService"/>: the parser
/// reads it and the refusal sentence speaks it from the same owner. A file that says only about the availability
/// section parses; a differently cased key is refused because the lookup is ordinal.
/// </summary>
public class AksServiceAvailabilityFieldTests
{
    [Fact]
    public void AFileWithOnlyAnAvailabilitySectionParses()
    {
        var parsed = AksService.Parse("""
            {
              "availability": {
                "state": "Available",
                "summary": "all clear",
                "reason": "none",
                "occurredAt": "2026-01-15T08:00:00Z"
              }
            }
            """);

        Assert.Null(parsed.Problem);
        var service = Assert.IsType<AksService>(parsed.Value);
        var availability = Assert.IsType<AksAvailability>(service.Availability!);
        Assert.Equal("Available", availability.State);
        Assert.Equal("all clear", availability.Summary);
        Assert.Equal("none", availability.Reason);
        Assert.Equal(new DateTimeOffset(2026, 1, 15, 8, 0, 0, TimeSpan.Zero), availability.OccurredAt);
        // The other service-level facts are absent.
        Assert.Null(service.PowerState);
        Assert.Null(service.ProvisioningState);
    }

    [Fact]
    public void AFileWithOnlyADifferentlyCasedAvailabilityKeyIsRefused()
    {
        var parsed = AksService.Parse("""
            {
              "Availability": {
                "state": "Available"
              }
            }
            """);

        Assert.Null(parsed.Value);
        Assert.Equal(
            "the file says nothing about the service: no availability, no powerState and no provisioningState",
            parsed.Problem);
    }

    [Fact]
    public void TheRefusalSentenceKeepsTheExactByteSequence()
    {
        var parsed = AksService.Parse("""{ "name": "aks-only" }""");

        Assert.Null(parsed.Value);
        Assert.Equal(
            "the file says nothing about the service: no availability, no powerState and no provisioningState",
            parsed.Problem);
    }
}
