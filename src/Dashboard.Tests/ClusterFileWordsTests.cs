namespace Dashboard.Tests;

/// <summary>
/// Pins the remaining cluster.json words the readers of <see cref="ClusterStatus"/> read as inline literals
/// (now named as private consts): <c>intervalSeconds</c> and <c>kubernetesVersion</c> (a status),
/// <c>usage</c>, <c>requests</c>, <c>limits</c> and <c>allocatable</c> (a resource), and
/// <c>pressures</c>, <c>unschedulable</c>, <c>pool</c>, <c>size</c>, <c>zone</c>, <c>kubeletVersion</c>,
/// <c>createdAt</c> and <c>count</c> (a node), <c>volumes</c> (a namespace), and
/// <c>workload</c>, <c>kind</c>, <c>node</c>, <c>containers</c>, <c>containersReady</c>, <c>restarts</c>,
/// <c>reason</c> and <c>startedAt</c> (a pod). The readers are internal, so every reading here goes through
/// the public <see cref="ClusterStatus.Parse" /> via <see cref="ClusterFixture.Read(string)" />, and the parsing is
/// pinned at the values the fully-populated file gives rather than at the const's own text.
/// </summary>
public class ClusterFileWordsTests
{
    private static ClusterStatus Read(string json) => ClusterFixture.Read(json);

    /// <summary>
    /// A fully populated node and pod, each with every part the file gives: the status's interval and version,
    /// the node's pressure list, its pool, its size, its zone, its kubelet version, its created moment and its
    /// pod count; and the pod's workload, its kind, its node, its two container numbers, its restart count, its
    /// reason and its started moment. The resources read the words they are given in - the node's allocatable
    /// and the pod's no-allocatable - and the namespace's volumes word is read at the volume it gives.
    /// </summary>
    [Fact]
    public void AFullyPopulatedNodeAndPodReadEveryFieldTheirNewConstsGive()
    {
        var status = Read("""
            {
              "generated": "2026-10-06T20:15:30Z",
              "intervalSeconds": 15,
              "kubernetesVersion": "v1.33.3",
              "nodes": [
                {
                  "name": "aks-system-12148983-vmss000000",
                  "ready": true,
                  "pressures": ["MemoryPressure", "DiskPressure"],
                  "unschedulable": false,
                  "pool": "system",
                  "size": "Standard_D4as_v6",
                  "zone": "2",
                  "kubeletVersion": "v1.33.3",
                  "createdAt": "2026-10-03T14:02:11Z",
                  "cpu":    { "usage": 812, "requests": 2450, "limits": 9100, "allocatable": 3860 },
                  "memory": { "usage": 9876543210, "requests": 6200000000, "limits": 11800000000, "allocatable": 13400000000 },
                  "pods": { "count": 63, "capacity": 110 }
                }
              ],
              "namespaces": [
                {
                  "name": "cmdemo3-prod",
                  "pods": [
                    {
                      "name": "db-0",
                      "workload": "db",
                      "kind": "StatefulSet",
                      "node": "aks-system-12148983-vmss000000",
                      "phase": "Running",
                      "ready": true,
                      "containers": 1,
                      "containersReady": 1,
                      "restarts": 1,
                      "reason": null,
                      "startedAt": "2026-10-04T02:11:09Z",
                      "cpu":    { "usage": 38, "requests": 250, "limits": 1000 },
                      "memory": { "usage": 1310000000, "requests": 1073741824, "limits": 2147483648 }
                    }
                  ],
                  "volumes": [ { "name": "data-db-0", "capacity": 8589934592, "phase": "Bound" } ]
                }
              ]
            }
            """);

        // The status's own words: intervalSeconds and kubernetesVersion.
        Assert.Equal(15, status.IntervalSeconds);
        Assert.Equal("v1.33.3", status.KubernetesVersion);

        // The node's words: pressures, pool, size, zone, kubeletVersion, createdAt, and the pod count.
        var node = Assert.Single(status.Nodes);
        Assert.Equal(["MemoryPressure", "DiskPressure"], node.Pressures);
        Assert.False(node.Unschedulable);
        Assert.Equal("system", node.Pool);
        Assert.Equal("Standard_D4as_v6", node.Size);
        Assert.Equal("2", node.Zone);
        Assert.Equal("v1.33.3", node.KubeletVersion);
        Assert.Equal(new DateTimeOffset(2026, 10, 3, 14, 2, 11, TimeSpan.Zero), node.CreatedAt);
        Assert.Equal(63, node.Pods);
        Assert.Equal(110, node.PodCapacity);

        // The node's resources: usage, requests, limits and allocatable.
        Assert.Equal(new ResourceUse(812, 2450, 9100, 3860), node.Cpu);
        Assert.Equal(new ResourceUse(9876543210, 6200000000, 11800000000, 13400000000), node.Memory);

        // The pod's words: workload, kind, node, containers, containersReady, restarts, reason and startedAt.
        var pod = Assert.Single(status.Pods).Pod;
        Assert.Equal("db", pod.Workload);
        Assert.Equal("StatefulSet", pod.Kind);
        Assert.Equal("aks-system-12148983-vmss000000", pod.Node);
        Assert.Equal(1, pod.Containers);
        Assert.Equal(1, pod.ContainersReady);
        Assert.Equal(1, pod.Restarts);
        Assert.Null(pod.Reason);
        Assert.Equal(new DateTimeOffset(2026, 10, 4, 2, 11, 9, TimeSpan.Zero), pod.StartedAt);

        // The pod's resources: usage, requests, limits and allocatable (the pod has no allocatable).
        Assert.Equal(new ResourceUse(38, 250, 1000), pod.Cpu);
        Assert.Equal(new ResourceUse(1310000000, 1073741824, 2147483648), pod.Memory);

        // The namespace's volumes word.
        var space = Assert.Single(status.Namespaces);
        Assert.Single(space.Volumes);
        Assert.Equal(ClusterFixture.EightGiB, space.Volumes.Single().Capacity);
    }
}
