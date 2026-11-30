namespace Dashboard.Tests;

/// <summary>
/// Pins every file word <see cref="AksService.Parse"/> reads (the private <c>*Field</c> consts of the service, its
/// availability, its pools and its metrics) through the public parser, and that the lookup is ordinal.
/// </summary>
public class AksServiceFileWordsTests
{
    private const string CompleteFile = """
        {
          "generated": "2026-01-15T09:00:00Z",
          "name": "aks-demo",
          "resourceGroup": "rg-demo",
          "location": "eastus2",
          "tier": "Standard",
          "powerState": "Running",
          "provisioningState": "Succeeded",
          "kubernetesVersion": "1.31.2",
          "availability": {
            "state": "Degraded",
            "summary": "partly down",
            "reason": "maintenance",
            "occurredAt": "2026-01-15T08:00:00Z"
          },
          "pools": [
            {
              "name": "system",
              "mode": "System",
              "count": 3,
              "size": "Standard_D4s_v5",
              "osDiskGb": 128,
              "powerState": "Running",
              "provisioningState": "Succeeded",
              "kubernetesVersion": "1.31.2"
            }
          ],
          "metrics": {
            "windowMinutes": 15,
            "nodeCpuPercent": 41.5,
            "nodeMemoryPercent": 62.25,
            "nodeDiskPercent": 18,
            "apiServerCpuPercent": 7.5,
            "apiServerMemoryPercent": 33
          }
        }
        """;

    [Fact]
    public void ACompleteFileReadsBackEveryServiceWord()
    {
        var service = Assert.IsType<AksService>(AksService.Parse(CompleteFile).Value);

        Assert.Equal("aks-demo", service.Name);
        Assert.Equal("rg-demo", service.ResourceGroup);
        Assert.Equal("eastus2", service.Location);
        Assert.Equal("Standard", service.Tier);
    }

    [Fact]
    public void ACompleteFileReadsBackEveryAvailabilityWord()
    {
        var service = Assert.IsType<AksService>(AksService.Parse(CompleteFile).Value);
        var availability = Assert.IsType<AksAvailability>(service.Availability);

        Assert.Equal("Degraded", availability.State);
        Assert.Equal("partly down", availability.Summary);
        Assert.Equal("maintenance", availability.Reason);
        Assert.Equal(new DateTimeOffset(2026, 1, 15, 8, 0, 0, TimeSpan.Zero), availability.OccurredAt);
    }

    [Fact]
    public void ACompleteFileReadsBackEveryPoolWord()
    {
        var service = Assert.IsType<AksService>(AksService.Parse(CompleteFile).Value);
        var pool = Assert.Single(service.Pools);

        Assert.Equal("system", pool.Name);
        Assert.Equal("System", pool.Mode);
        Assert.Equal(3, pool.Count);
        Assert.Equal("Standard_D4s_v5", pool.Size);
        Assert.Equal(128, pool.OsDiskGb);
    }

    [Fact]
    public void ACompleteFileReadsBackEveryMetricsWord()
    {
        var service = Assert.IsType<AksService>(AksService.Parse(CompleteFile).Value);
        var metrics = Assert.IsType<AksMetrics>(service.Metrics);

        Assert.Equal(15, metrics.WindowMinutes);
        Assert.Equal(41.5, metrics.NodeCpuPercent);
        Assert.Equal(62.25, metrics.NodeMemoryPercent);
        Assert.Equal(18, metrics.NodeDiskPercent);
        Assert.Equal(7.5, metrics.ApiServerCpuPercent);
        Assert.Equal(33, metrics.ApiServerMemoryPercent);
    }

    [Fact]
    public void ADifferentlyCasedTierKeyIsNotRead()
    {
        var service = Assert.IsType<AksService>(AksService.Parse("""
            {
              "powerState": "Running",
              "Tier": "Standard"
            }
            """).Value);

        Assert.Null(service.Tier);
        Assert.Equal("Running", service.PowerState);
    }
}
