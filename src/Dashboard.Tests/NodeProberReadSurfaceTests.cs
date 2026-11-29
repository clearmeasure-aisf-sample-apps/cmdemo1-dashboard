using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// Pins the one-per-endpoint rule of <see cref="NodeProber" />: every endpoint the dashboard reads keeps its own named
/// public read method, called by name from <see cref="DashboardMonitor" />, rather than one generic or registry read.
/// </summary>
public class NodeProberReadSurfaceTests
{
    public static TheoryData<string, Type> NamedReads => new()
    {
        { nameof(NodeProber.ReadTelemetryAsync), typeof(TelemetrySnapshot) },
        { nameof(NodeProber.ReadHealthDetailAsync), typeof(HealthDetail) },
        { nameof(NodeProber.ReadBuildAsync), typeof(BuildInfo) },
        { nameof(NodeProber.ReadOwnBuildAsync), typeof(BuildInfo) },
        { nameof(NodeProber.ReadDeliveryAsync), typeof(DeliveryReport) },
        { nameof(NodeProber.ReadWorkItemsAsync), typeof(WorkItemsReport) },
        { nameof(NodeProber.ReadCostAsync), typeof(CostReport) },
        { nameof(NodeProber.ReadDeploymentsAsync), typeof(DeploymentsReport) },
        { nameof(NodeProber.ReadResourceHealthAsync), typeof(ResourceHealthReport) },
    };

    [Theory]
    [MemberData(nameof(NamedReads))]
    public void EachEndpointHasItsOwnNamedNonGenericReadReturningItsReport(string name, Type report)
    {
        var method = typeof(NodeProber).GetMethod(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(method);
        Assert.False(method.IsGenericMethod);
        Assert.Equal(typeof(Task<>).MakeGenericType(report), method.ReturnType);
        Assert.Equal(typeof(CancellationToken), method.GetParameters()[^1].ParameterType);
    }

    [Fact]
    public void ThePublicReadSurfaceIsExactlyTheNamedReads()
    {
        var expected = NamedReads.Select(row => (string)row[0]).Order().ToArray();

        var actual = typeof(NodeProber)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(method => method.Name)
            .Where(name => name.StartsWith("Read", StringComparison.Ordinal))
            .Order()
            .ToArray();

        Assert.Equal(expected, actual);
    }
}
