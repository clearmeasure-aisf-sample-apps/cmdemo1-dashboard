using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// The two Pending headlines of <see cref="ServingAssessment.Headline" /> differ by one word on purpose: a rotation
/// checks which regions serve, a plain deployable which region serves. Pinned side by side so that merging the two
/// named words into one fails here.
/// </summary>
public class ServingAssessmentHeadlineWordsTests
{
    private static NodeHealth Primary(HealthState state, string region) => new($"app-{region}", region, true, state);

    private static NodeHealth Standby(HealthState state, string region) => new($"app-{region}", region, false, state);

    [Fact]
    public void TheRotationAndThePlainDeployableSayTheirPendingHeadlinesInDifferentWords()
    {
        var rotation = ServingAssessment.Assess(
            [Primary(Pending, "westus3"), Primary(Healthy, "centralus"), Standby(Healthy, "eastus2")], frontDoor: Healthy);
        var plain = ServingAssessment.Assess(
            [Primary(Pending, "westus3"), Standby(Healthy, "eastus2")], frontDoor: Healthy);

        Assert.Equal(ServingState.Pending, rotation.State);
        Assert.True(rotation.IsRotation);
        Assert.Equal("Checking which regions serve traffic", rotation.Headline);
        Assert.Equal(ServingState.Pending, plain.State);
        Assert.False(plain.IsRotation);
        Assert.Equal("Checking which region serves traffic", plain.Headline);
        Assert.NotEqual(rotation.Headline, plain.Headline);
    }
}
