using static Dashboard.Tests.ClusterFixture;

namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="ClusterText.PodWords" /> says a pod's row in, arm by arm: the finished row, the starting row
/// with and without a reason, the pending row with a known age or without one, and the running row that names no
/// reason and falls back to its capitalised <c>Not ready</c>.
/// </summary>
public class ClusterTextPodWordsTests
{
    [Fact]
    public void TheFinishedRowIsSaidFinished()
    {
        Assert.Equal("Finished", ClusterText.PodWords(Pod("job", ClusterPod.Succeeded, false, reason: "Completed"), PodState.Finished, Generated));
    }

    [Fact]
    public void TheStartingRowIsItsWordWithAndWithoutAReason()
    {
        Assert.Equal("Starting", ClusterText.PodWords(Pod("ui", ready: false, age: TimeSpan.FromSeconds(30)), PodState.Starting, Generated));
        Assert.Equal("Starting: ContainerCreating", ClusterText.PodWords(Pod("ui", ClusterPod.Pending, false, reason: "ContainerCreating", age: TimeSpan.FromSeconds(30)), PodState.Starting, Generated));
    }

    [Fact]
    public void ThePendingRowIsPendingForItsAgeOrFallsBackToItsReasonOrItsPhase()
    {
        Assert.Equal("Pending for 12 min", ClusterText.PodWords(Pod("ui", ClusterPod.Pending, false, age: TimeSpan.FromMinutes(12)), PodState.Unhealthy, Generated));
        Assert.Equal("Pending for 12 min: ImagePullBackOff", ClusterText.PodWords(Pod("ui", ClusterPod.Pending, false, reason: "ImagePullBackOff", age: TimeSpan.FromMinutes(12)), PodState.Unhealthy, Generated));
        Assert.Equal("ImagePullBackOff", ClusterText.PodWords(Pod("ui", ClusterPod.Pending, false, reason: "ImagePullBackOff", started: false), PodState.Unhealthy, Generated));
        Assert.Equal(ClusterPod.Pending, ClusterText.PodWords(Pod("ui", ClusterPod.Pending, false, started: false), PodState.Unhealthy, Generated));
    }

    [Fact]
    public void TheRunningRowWithNoReasonIsNotReady()
    {
        Assert.Equal("Not ready", ClusterText.PodWords(Pod("ui", ready: false), PodState.Unhealthy, Generated));
    }
}
