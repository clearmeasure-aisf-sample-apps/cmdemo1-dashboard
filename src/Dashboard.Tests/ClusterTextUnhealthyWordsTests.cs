using static Dashboard.Tests.ClusterFixture;

namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="ClusterText.UnhealthyWords" /> says an unhealthy pod in, the one home of the rule the cluster
/// card's problem line and the event strip both stand on: a running pod that names no reason is
/// <c>not ready</c> (the internal <c>ClusterText.NotReady</c>), and every other pod is what <see cref="ClusterText.PodWords" /> says of it as
/// an unhealthy pod.
/// </summary>
public class ClusterTextUnhealthyWordsTests
{
    [Fact]
    public void ARunningPodWithNoReasonIsNotReady()
    {
        Assert.Equal("not ready", ClusterText.UnhealthyWords(Pod("ui", ready: false), Generated));
        Assert.Equal("not ready", ClusterText.UnhealthyWords(Pod("ui", ready: false, age: TimeSpan.FromDays(2)), Generated));
    }

    [Fact]
    public void ARunningPodWithAReasonIsItsReason()
    {
        Assert.Equal("CrashLoopBackOff", ClusterText.UnhealthyWords(Pod("ui", ready: false, reason: "CrashLoopBackOff"), Generated));
    }

    [Fact]
    public void APendingPodIsPendingForItsAge()
    {
        var pod = Pod("new", ClusterPod.Pending, false, age: TimeSpan.FromMinutes(12));
        Assert.Equal("Pending for 12 min", ClusterText.UnhealthyWords(pod, Generated));
    }

    [Theory]
    [InlineData(ClusterPod.Failed, "Error", "Error")]
    [InlineData(ClusterPod.Failed, null, ClusterPod.Failed)]
    [InlineData(ClusterPod.Unknown, "NodeLost", "NodeLost")]
    [InlineData(ClusterPod.Unknown, null, ClusterPod.Unknown)]
    public void AFailedOrUnknownPodIsItsReasonOrItsPhase(string phase, string? reason, string expected)
    {
        Assert.Equal(expected, ClusterText.UnhealthyWords(Pod("job", phase, false, reason: reason), Generated));
    }

    [Theory]
    [InlineData(ClusterPod.Running, null)]
    [InlineData(ClusterPod.Running, "CrashLoopBackOff")]
    [InlineData(ClusterPod.Pending, null)]
    [InlineData(ClusterPod.Failed, "Error")]
    [InlineData(ClusterPod.Unknown, null)]
    public void TheWordsAreWhatAProblemWithThePodSaysAfterItsName(string phase, string? reason)
    {
        var pod = Pod("ui", phase, false, reason: reason, age: TimeSpan.FromMinutes(30));
        Assert.Equal(
            $"{ClusterText.PodIn(pod, "apps")}: {ClusterText.UnhealthyWords(pod, Generated)}",
            ClusterAssessment.PodProblem(pod, "apps", Generated));
    }

    [Fact]
    public void ANullPodThrows()
    {
        Assert.Throws<ArgumentNullException>(() => ClusterText.UnhealthyWords(null!, Generated));
    }
}
