using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// The two Pending headlines differ by one word on purpose: a rotation checks which regions serve, a plain deployable
/// which region serves. Pinned side by side so that a merge of the two words fails.
/// </summary>
public class ServingAssessmentHeadlineWordsTests
{
    [Fact]
    public void TheRotationAndThePlainPendingHeadlinesStayApart()
    {
        var rotation = ServingAssessment.Assess(
            [NodeHealths.Primary(Pending), NodeHealths.Primary(Healthy, "eastus2")], Healthy);
        var plain = ServingAssessment.Assess(
            [NodeHealths.Primary(Pending), NodeHealths.Standby(Healthy)], Healthy);

        Assert.True(rotation.IsRotation);
        Assert.False(plain.IsRotation);
        Assert.Equal(ServingState.Pending, rotation.State);
        Assert.Equal(ServingState.Pending, plain.State);
        Assert.Equal("Checking which regions serve traffic", rotation.Headline);
        Assert.Equal("Checking which region serves traffic", plain.Headline);
        Assert.NotEqual(rotation.Headline, plain.Headline);
    }
}
