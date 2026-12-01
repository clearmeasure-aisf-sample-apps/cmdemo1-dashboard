using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// Pins the field words the cluster's status file uses in its readers (#3056): the top-level
/// <c>intervalSeconds</c> and <c>kubernetesVersion</c> in <see cref="ClusterStatus.Parse"/>, the resource
/// words <c>usage</c>, <c>requests</c>, <c>limits</c> and <c>allocatable</c> in <see cref="ResourceUse.Read"/>,
/// the node words <c>pressures</c>, <c>unschedulable</c>, <c>pool</c>, <c>size</c>, <c>zone</c>,
/// <c>kubeletVersion</c>, <c>createdAt</c> and <c>count</c> in <see cref="ClusterNode.Read"/>, the
/// namespace word <c>volumes</c> in <see cref="ClusterNamespace.Read"/>, and the pod words
/// <c>workload</c>, <c>kind</c>, <c>node</c>, <c>containers</c>, <c>containersReady</c>, <c>restarts</c>,
/// <c>reason</c> and <c>startedAt</c> in <see cref="ClusterPod.Read"/>. They are private consts beside the
/// existing word consts, so a mistyped copy in one reader cannot silently read <c>null</c> / <c>false</c> /
/// <c>0</c> while the true word sits untyped in another.
/// </summary>
public class ClusterStatusFieldWordsTests
{
    private static ClusterStatus Read(string json) => ClusterFixture.Read(json);

    /// <summary>
    /// A fully populated node and pod element: every field the new consts read is present and read back,
    /// so the consts stand behind the readings rather than untyped literals.
    /// </summary>
    [Fact]
    public void AFullyPopulatedNodeAndPodElementReadsEveryNewField()
    {
        var status = Read("""
            { "generated": "2026-10-06T20:15:30Z", "intervalSeconds": 15, "kubernetesVersion": "v1.33.3",
              "nodes": [ { "name": "node-1", "ready": true,
                           "pressures": ["MemoryPressure"], "unschedulable": false,
                           "pool": "system", "size": "Standard_D4as_v6", "zone": "north",
                           "kubeletVersion": "v1.33.3", "createdAt": "2026-10-03T18:15:30Z",
                           "cpu": { "usage": 812, "requests": 2450, "limits": 9100, "allocatable": 3860 },
                           "memory": { "usage": 9876543210, "requests": 6200000000, "limits": 11800000000, "allocatable": 13400000000 },
                           "pods": { "count": 63, "capacity": 110 } } ],
              "namespaces": [ { "name": "apps",
                               "volumes": [ { "name": "data", "capacity": 8589934592, "phase": "Bound" } ],
                               "pods": [ { "name": "web-1", "workload": "web", "kind": "Deployment",
                                          "node": "node-1", "phase": "Running", "ready": true,
                                          "containers": 1, "containersReady": 1, "restarts": 2,
                                          "reason": "CrashLoopBackOff", "startedAt": "2026-10-05T19:15:30Z",
                                          "cpu": { "usage": 10, "requests": 100, "limits": 500 },
                                          "memory": { "usage": 104857600, "requests": 268435456, "limits": 536870912 } } ] } ] }
            """);

        var node = Assert.Single(status.Nodes);
        var pod = Assert.Single(status.Pods).Pod;

        // Top-level words.
        Assert.Equal(15, status.IntervalSeconds);
        Assert.Equal("v1.33.3", status.KubernetesVersion);

        // Node words.
        Assert.Equal("MemoryPressure", Assert.Single(node.Pressures));
        Assert.False(node.Unschedulable);
        Assert.Equal("system", node.Pool);
        Assert.Equal("Standard_D4as_v6", node.Size);
        Assert.Equal("north", node.Zone);
        Assert.Equal("v1.33.3", node.KubeletVersion);
        Assert.Equal(new DateTimeOffset(2026, 10, 3, 18, 15, 30, TimeSpan.Zero), node.CreatedAt);

        // Node resource words.
        Assert.Equal(812d, node.Cpu.Usage);
        Assert.Equal(2450d, node.Cpu.Requests);
        Assert.Equal(9100d, node.Cpu.Limits);
        Assert.Equal(3860d, node.Cpu.Allocatable);
        Assert.Equal(9876543210d, node.Memory.Usage);
        Assert.Equal(6200000000d, node.Memory.Requests);
        Assert.Equal(11800000000d, node.Memory.Limits);
        Assert.Equal(13400000000d, node.Memory.Allocatable);

        // Node pod-count words.
        Assert.Equal(63, node.Pods);
        Assert.Equal(110, node.PodCapacity);

        // Pod words.
        Assert.Equal("web", pod.Workload);
        Assert.Equal("Deployment", pod.Kind);
        Assert.Equal("node-1", pod.Node);
        Assert.Equal(ClusterPod.Running, pod.Phase);
        Assert.True(pod.Ready);
        Assert.Equal(1, pod.Containers);
        Assert.Equal(1, pod.ContainersReady);
        Assert.Equal(2, pod.Restarts);
        Assert.Equal("CrashLoopBackOff", pod.Reason);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 19, 15, 30, TimeSpan.Zero), pod.StartedAt);

        // Pod resource words.
        Assert.Equal(10d, pod.Cpu.Usage);
        Assert.Equal(100d, pod.Cpu.Requests);
        Assert.Equal(500d, pod.Cpu.Limits);
        Assert.Null(pod.Cpu.Allocatable);
        Assert.Equal(104857600d, pod.Memory.Usage);
        Assert.Equal(268435456d, pod.Memory.Requests);
        Assert.Equal(536870912d, pod.Memory.Limits);
        Assert.Null(pod.Memory.Allocatable);

        // Namespace word.
        var space = Assert.Single(status.Namespaces);
        var volume = Assert.Single(space.Volumes);
        Assert.Equal("data", volume.Name);
        Assert.Equal(8589934592d, volume.Capacity);
        Assert.Equal("Bound", volume.Phase);
    }

    /// <summary>
    /// The new consts hold the words of the file contract: a rename of a const is a rename of the file word, so it
    /// shows up in the reading rather than hiding as an untyped literal in one reader.
    /// </summary>
    [Theory]
    [InlineData("IntervalSecondsWord", "intervalSeconds")]
    [InlineData("KubernetesVersionWord", "kubernetesVersion")]
    [InlineData("UsageWord", "usage")]
    [InlineData("RequestsWord", "requests")]
    [InlineData("LimitsWord", "limits")]
    [InlineData("AllocatableWord", "allocatable")]
    [InlineData("PressuresWord", "pressures")]
    [InlineData("UnschedulableWord", "unschedulable")]
    [InlineData("PoolWord", "pool")]
    [InlineData("SizeWord", "size")]
    [InlineData("ZoneWord", "zone")]
    [InlineData("KubeletVersionWord", "kubeletVersion")]
    [InlineData("CreatedAtWord", "createdAt")]
    [InlineData("CountWord", "count")]
    [InlineData("VolumesWord", "volumes")]
    [InlineData("WorkloadWord", "workload")]
    [InlineData("KindWord", "kind")]
    [InlineData("NodeWord", "node")]
    [InlineData("ContainersWord", "containers")]
    [InlineData("ContainersReadyWord", "containersReady")]
    [InlineData("RestartsWord", "restarts")]
    [InlineData("ReasonWord", "reason")]
    [InlineData("StartedAtWord", "startedAt")]
    public void EachFieldWordConstIsTheTextOfItsFileWord(string name, string word)
    {
        var type = name switch
        {
            "IntervalSecondsWord" or "KubernetesVersionWord" => typeof(ClusterStatus),
            "UsageWord" or "RequestsWord" or "LimitsWord" or "AllocatableWord" => typeof(ResourceUse),
            "PressuresWord" or "UnschedulableWord" or "PoolWord" or "SizeWord" or "ZoneWord"
                or "KubeletVersionWord" or "CreatedAtWord" or "CountWord" => typeof(ClusterNode),
            "VolumesWord" => typeof(ClusterNamespace),
            "WorkloadWord" or "KindWord" or "NodeWord" or "ContainersWord" or "ContainersReadyWord"
                or "RestartsWord" or "ReasonWord" or "StartedAtWord" => typeof(ClusterPod),
            _ => throw new InvalidOperationException(name)
        };

        var field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{name} is a const.");
        Assert.False(field.IsPublic, $"{name} is private, not public.");
        Assert.Equal(word, (string)field.GetRawConstantValue()!);
    }
}
