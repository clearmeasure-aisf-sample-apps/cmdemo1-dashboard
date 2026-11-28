using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// The runtime readers' refusal of an entry that is not a JSON object, <c>{place}: not an object.</c>, held once in
/// <see cref="FileProblems.NotAnObjectAt" /> instead of typed out by <see cref="TopologyParser" /> and
/// <see cref="RuntimeManifestParser" /> (#2418). The words are pinned here so the holder cannot be reworded quietly,
/// and the topology and manifest readers' refusals are walked through to show the readers still say them, in the same
/// words the page has always shown.
/// </summary>
public class FileProblemsNotAnObjectAtTests
{
    [Fact]
    public void ADottedPlaceEndsInTheSentence()
    {
        Assert.Equal("environments[1]: not an object.", FileProblems.NotAnObjectAt("environments[1]"));
    }

    [Fact]
    public void ATopLevelPlaceEndsInTheSentence()
    {
        Assert.Equal("cluster: not an object.", FileProblems.NotAnObjectAt("cluster"));
    }

    [Fact]
    public void ATopologyEnvironmentThatIsNoObjectRefusesItByTheHolder()
    {
        var errors = Errors("""{ "environments": [ 7 ] }""");

        Assert.Equal([FileProblems.NotAnObjectAt("environments[0]")], errors);
    }

    [Fact]
    public void ATopologyClusterThatIsNoObjectRefusesItByTheHolder()
    {
        var errors = Errors("""{ "environments": [], "cluster": "aks-cmdemo1" }""");

        Assert.Equal([FileProblems.NotAnObjectAt("cluster")], errors);
    }

    [Fact]
    public void ARuntimeManifestEntryThatIsNoObjectRefusesItByTheHolder()
    {
        var result = RuntimeManifestParser.ParseManifest("""{ "environment": "tdd", "nodes": [ 7 ] }""");

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.NotAnObjectAt("nodes[0]"), result.Errors);
    }

    [Fact]
    public void AnEnvironmentWithoutItsNameStillRefusesWithMissingOrEmpty()
    {
        var errors = Errors("""{ "environments": [ {} ] }""");

        Assert.Equal(["environments[0].name: missing or empty."], errors);
    }
}
