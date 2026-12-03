namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="ClusterText.PodWords"/> says of a pod in its row: the finished and the starting arm, the
/// pending arm with and without an age, and the running arm that names no reason.
/// </summary>
public class ClusterTextPodWordsTests
{
    private static readonly DateTimeOffset AsOf = ClusterFixture.Generated;

    [Fact]
    public void FinishedPodIsFinished() =>
        Assert.Equal("Finished", ClusterText.PodWords(
            ClusterFixture.Pod("job", phase: ClusterPod.Succeeded, ready: false, reason: "Completed"), PodState.Finished, AsOf));

    [Fact]
    public void StartingPodIsStarting() =>
        Assert.Equal("Starting", ClusterText.PodWords(
            ClusterFixture.Pod("ui", ready: false, age: TimeSpan.FromSeconds(30)), PodState.Starting, AsOf));

    [Fact]
    public void StartingPodSaysItsReasonAfterStarting() =>
        Assert.Equal("Starting: ContainerCreating", ClusterText.PodWords(
            ClusterFixture.Pod("ui", ready: false, reason: "ContainerCreating"), PodState.Starting, AsOf));

    [Fact]
    public void PendingPodSaysHowLongItHasBeenPending() =>
        Assert.Equal("Pending for 12 min", ClusterText.PodWords(
            ClusterFixture.Pod("ui", phase: ClusterPod.Pending, ready: false, age: TimeSpan.FromMinutes(12)), PodState.Unhealthy, AsOf));

    [Fact]
    public void PendingPodWithNoAgeFallsBackToItsReason() =>
        Assert.Equal("ImagePullBackOff", ClusterText.PodWords(
            ClusterFixture.Pod("ui", phase: ClusterPod.Pending, ready: false, reason: "ImagePullBackOff", started: false), PodState.Unhealthy, AsOf));

    [Fact]
    public void PendingPodWithNoAgeAndNoReasonFallsBackToPending() =>
        Assert.Equal(ClusterPod.Pending, ClusterText.PodWords(
            ClusterFixture.Pod("ui", phase: ClusterPod.Pending, ready: false, started: false), PodState.Unhealthy, AsOf));

    [Fact]
    public void RunningPodWithNoReasonIsNotReady() =>
        Assert.Equal("Not ready", ClusterText.PodWords(
            ClusterFixture.Pod("ui", ready: false), PodState.Unhealthy, AsOf));
}
