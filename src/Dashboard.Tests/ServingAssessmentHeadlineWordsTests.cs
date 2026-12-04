namespace Dashboard.Tests;

/// <summary>
/// The headline words <see cref="ServingAssessment" /> names as private consts (#3245): the two Pending headlines
/// differ by one word on purpose, so a later merge of their consts fails here; and every shape keeps its words
/// character for character.
/// </summary>
public class ServingAssessmentHeadlineWordsTests
{
    private static readonly NodeHealth West = new("app-west", "westus3", true, HealthState.Healthy);
    private static readonly NodeHealth East = new("app-east", "eastus2", true, HealthState.Healthy);
    private static readonly NodeHealth Standby = new("app-north", "northeurope", false, HealthState.Healthy);

    [Fact]
    public void TheRotationAndThePlainPendingHeadlinesStayOneWordApart()
    {
        var rotation = new ServingAssessment(ServingState.Pending, null, null, HealthState.Healthy, null, [West, East]);
        var plain = new ServingAssessment(ServingState.Pending, null, null, null);

        Assert.Equal("Checking which regions serve traffic", rotation.Headline);
        Assert.Equal("Checking which region serves traffic", plain.Headline);
        Assert.NotEqual(rotation.Headline, plain.Headline);
    }

    [Theory]
    [InlineData(ServingState.Pending, "Checking westus3")]
    [InlineData(ServingState.Primary, "Serves traffic: westus3")]
    [InlineData(ServingState.FailedOver, "Serves traffic: westus3")]
    [InlineData(ServingState.Down, "Not serving: westus3")]
    public void TheOnlyNodeLeadsItsLabelWithItsWords(ServingState state, string headline)
    {
        var assessment = new ServingAssessment(state, West, null, null, OnlyNode: West);

        Assert.Equal(headline, assessment.Headline);
    }

    [Theory]
    [InlineData(ServingState.NoNodes, "No nodes in the topology")]
    [InlineData(ServingState.Primary, "Expected to serve traffic: westus3 (primary)")]
    [InlineData(ServingState.Down, "No healthy node: nothing can serve traffic")]
    public void APlainDeployableSaysItsWords(ServingState state, string headline)
    {
        var assessment = new ServingAssessment(state, West, null, null);

        Assert.Equal(headline, assessment.Headline);
    }

    [Fact]
    public void ARotationAndAPlainDeployableFailOverInTheSameWords()
    {
        var rotation = new ServingAssessment(ServingState.FailedOver, Standby, null, HealthState.Healthy, null, [West, East]);
        var plain = new ServingAssessment(ServingState.FailedOver, Standby, West, null);

        Assert.Equal("Failed over to northeurope", rotation.Headline);
        Assert.Equal("Failed over to northeurope", plain.Headline);
    }

    [Fact]
    public void ARotationWithNoHealthyRegionSaysSo()
    {
        var assessment = new ServingAssessment(ServingState.Down, null, null, HealthState.Unhealthy, null, [West, East]);

        Assert.Equal("No region is healthy", assessment.Headline);
    }
}
