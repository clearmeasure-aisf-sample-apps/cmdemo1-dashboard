using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// Pins the field words the readers of <see cref="ClusterStatus" /> name as private consts beside the shared element
/// words (#3056): <c>intervalSeconds</c> and <c>kubernetesVersion</c> on <see cref="ClusterStatus" />, the resource
/// words on <see cref="ResourceUse" />, the node's fields on <see cref="ClusterNode" />, <c>volumes</c> on
/// <see cref="ClusterNamespace" /> and the pod's fields on <see cref="ClusterPod" />. Each const is read by exactly
/// one record, so each is private to that record; a rename of a const is a rename of the file word, so it shows up
/// in the reading rather than hiding as an untyped literal in one reader. As in <see cref="ClusterElementWordsTests" />,
/// the consts' own text is pinned by reflection and the reading goes through the public
/// <see cref="ClusterStatus.Parse" /> via <c>ClusterFixture.Read</c>.
/// </summary>
public class ClusterElementFieldWordsTests
{
    private static ClusterStatus Read(string json) => ClusterFixture.Read(json);

    /// <summary>The text of one private const of <paramref name="record"/>, reached by reflection under its own name.</summary>
    private static string WordOf(Type record, string name)
    {
        var field = record.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{name} is a const.");
        Assert.False(field.IsPublic, $"{name} is private, not public.");
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>
    /// A fully populated node and pod element: every field the new consts read is read back - the file's
    /// <c>intervalSeconds</c> and <c>kubernetesVersion</c>, each resource's <c>usage</c>/<c>requests</c>/<c>limits</c>
    /// and the node's <c>allocatable</c>, the node's <c>pressures</c>/<c>unschedulable</c>/<c>pool</c>/<c>size</c>/
    /// <c>zone</c>/<c>kubeletVersion</c>/<c>createdAt</c> and its pod count, and the pod's <c>workload</c>/<c>kind</c>/
    /// <c>node</c>/<c>containers</c>/<c>containersReady</c>/<c>restarts</c>/<c>reason</c>/<c>startedAt</c>.
    /// </summary>
    [Fact]
    public void AFullyPopulatedNodeAndPodElementReadsEveryFieldTheNewConstsRead()
    {
        var status = Read("""
            { "generated": "2026-10-06T20:15:30Z",
              "intervalSeconds": 30,
              "kubernetesVersion": "v1.34.1",
              "nodes": [ { "name": "node-1",
                           "ready": true,
                           "pressures": [ "MemoryPressure", "DiskPressure" ],
                           "unschedulable": true,
                           "pool": "system",
                           "size": "Standard_D4as_v6",
                           "zone": "westus2-1",
                           "kubeletVersion": "v1.34.1",
                           "createdAt": "2026-10-03T20:15:30Z",
                           "cpu": { "usage": 812, "requests": 2450, "limits": 9100, "allocatable": 3860 },
                           "memory": { "usage": 9876543210, "requests": 6200000000, "limits": 11800000000, "allocatable": 13400000000 },
                           "pods": { "count": 63, "capacity": 110 } } ],
              "namespaces": [ { "name": "apps",
                                "pods": [ { "name": "web-1",
                                            "workload": "web",
                                            "kind": "Deployment",
                                            "node": "node-1",
                                            "phase": "Running",
                                            "ready": true,
                                            "containers": 2,
                                            "containersReady": 1,
                                            "restarts": 4,
                                            "reason": "CrashLoopBackOff",
                                            "startedAt": "2026-10-06T19:15:30Z",
                                            "cpu": { "usage": 10, "requests": 100, "limits": 500 },
                                            "memory": { "usage": 104857600, "requests": 268435456, "limits": 536870912 } } ],
                                "volumes": [ { "name": "data", "capacity": 8589934592, "phase": "Bound" } ] } ] }
            """);

        Assert.Equal(30, status.IntervalSeconds);
        Assert.Equal("v1.34.1", status.KubernetesVersion);

        var node = Assert.Single(status.Nodes);
        Assert.Equal(["MemoryPressure", "DiskPressure"], node.Pressures);
        Assert.True(node.Unschedulable);
        Assert.Equal("system", node.Pool);
        Assert.Equal("Standard_D4as_v6", node.Size);
        Assert.Equal("westus2-1", node.Zone);
        Assert.Equal("v1.34.1", node.KubeletVersion);
        Assert.Equal(new DateTimeOffset(2026, 10, 3, 20, 15, 30, TimeSpan.Zero), node.CreatedAt);
        Assert.Equal(812d, node.Cpu.Usage);
        Assert.Equal(2450d, node.Cpu.Requests);
        Assert.Equal(9100d, node.Cpu.Limits);
        Assert.Equal(3860d, node.Cpu.Allocatable);
        Assert.Equal(9876543210d, node.Memory.Usage);
        Assert.Equal(6200000000d, node.Memory.Requests);
        Assert.Equal(11800000000d, node.Memory.Limits);
        Assert.Equal(13400000000d, node.Memory.Allocatable);
        Assert.Equal(63, node.Pods);
        Assert.Equal(110, node.PodCapacity);

        var space = Assert.Single(status.Namespaces);
        var pod = Assert.Single(space.Pods);
        Assert.Equal("web", pod.Workload);
        Assert.Equal("Deployment", pod.Kind);
        Assert.Equal("node-1", pod.Node);
        Assert.Equal(ClusterPod.Running, pod.Phase);
        Assert.Equal(2, pod.Containers);
        Assert.Equal(1, pod.ContainersReady);
        Assert.Equal(4, pod.Restarts);
        Assert.Equal("CrashLoopBackOff", pod.Reason);
        Assert.Equal(new DateTimeOffset(2026, 10, 6, 19, 15, 30, TimeSpan.Zero), pod.StartedAt);
        Assert.Equal(10d, pod.Cpu.Usage);
        Assert.Equal(100d, pod.Cpu.Requests);
        Assert.Equal(500d, pod.Cpu.Limits);
        Assert.Null(pod.Cpu.Allocatable);
        Assert.Equal(104857600d, pod.Memory.Usage);
        Assert.Equal(268435456d, pod.Memory.Requests);
        Assert.Equal(536870912d, pod.Memory.Limits);
        Assert.Null(pod.Memory.Allocatable);

        var volume = Assert.Single(space.Volumes);
        Assert.Equal(8589934592d, volume.Capacity);
        Assert.Equal("Bound", volume.Phase);
    }

    /// <summary>The consts on <see cref="ClusterStatus" /> hold the words of the file contract they read.</summary>
    [Theory]
    [InlineData("IntervalSecondsWord", "intervalSeconds")]
    [InlineData("KubernetesVersionWord", "kubernetesVersion")]
    public void EachClusterStatusFieldWordConstIsTheTextOfItsFileWord(string name, string word)
    {
        Assert.Equal(word, WordOf(typeof(ClusterStatus), name));
    }

    /// <summary>The resource word consts on <see cref="ResourceUse" /> hold the words of the file contract they read.</summary>
    [Theory]
    [InlineData("UsageWord", "usage")]
    [InlineData("RequestsWord", "requests")]
    [InlineData("LimitsWord", "limits")]
    [InlineData("AllocatableWord", "allocatable")]
    public void EachResourceFieldWordConstIsTheTextOfItsFileWord(string name, string word)
    {
        Assert.Equal(word, WordOf(typeof(ResourceUse), name));
    }

    /// <summary>The node field word consts on <see cref="ClusterNode" /> hold the words of the file contract they read.</summary>
    [Theory]
    [InlineData("PressuresWord", "pressures")]
    [InlineData("UnschedulableWord", "unschedulable")]
    [InlineData("PoolWord", "pool")]
    [InlineData("SizeWord", "size")]
    [InlineData("ZoneWord", "zone")]
    [InlineData("KubeletVersionWord", "kubeletVersion")]
    [InlineData("CreatedAtWord", "createdAt")]
    [InlineData("CountWord", "count")]
    public void EachNodeFieldWordConstIsTheTextOfItsFileWord(string name, string word)
    {
        Assert.Equal(word, WordOf(typeof(ClusterNode), name));
    }

    /// <summary>The volume list word const on <see cref="ClusterNamespace" /> holds the word of the file contract it reads.</summary>
    [Fact]
    public void TheNamespaceVolumesWordConstIsTheTextOfItsFileWord()
    {
        Assert.Equal("volumes", WordOf(typeof(ClusterNamespace), "VolumesWord"));
    }

    /// <summary>The pod field word consts on <see cref="ClusterPod" /> hold the words of the file contract they read.</summary>
    [Theory]
    [InlineData("WorkloadWord", "workload")]
    [InlineData("KindWord", "kind")]
    [InlineData("NodeWord", "node")]
    [InlineData("ContainersWord", "containers")]
    [InlineData("ContainersReadyWord", "containersReady")]
    [InlineData("RestartsWord", "restarts")]
    [InlineData("ReasonWord", "reason")]
    [InlineData("StartedAtWord", "startedAt")]
    public void EachPodFieldWordConstIsTheTextOfItsFileWord(string name, string word)
    {
        Assert.Equal(word, WordOf(typeof(ClusterPod), name));
    }
}
