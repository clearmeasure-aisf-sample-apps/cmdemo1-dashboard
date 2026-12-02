using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// The runtime readers' refusals of an entry that is not a JSON array, <c>{place}: not an array.</c> and
/// <c>{place}: missing or not an array.</c>, held once in <see cref="FileProblems.NotAnArrayAt" /> and
/// <see cref="FileProblems.MissingOrNotAnArray" /> instead of typed out by <see cref="TopologyParser" /> and
/// <see cref="RuntimeManifestParser" /> (#3096). The words are pinned here so the holder cannot be reworded quietly,
/// and both readers are walked through to show they still say them, in the same words the page has always shown.
/// </summary>
public class FileProblemsNotAnArrayAtTests
{
    [Fact]
    public void ADottedPlaceEndsInTheNotAnArraySentence()
    {
        Assert.Equal("environments[0].nodes: not an array.", FileProblems.NotAnArrayAt("environments[0].nodes"));
    }

    [Fact]
    public void ATopLevelPlaceEndsInTheMissingOrNotAnArraySentence()
    {
        Assert.Equal("environments: missing or not an array.", FileProblems.MissingOrNotAnArray("environments"));
    }

    [Fact]
    public void ATopologyWhoseEnvironmentsIsNoArrayRefusesItByTheHolder()
    {
        var errors = Errors("""{ "environments": { } }""");

        Assert.Equal([FileProblems.MissingOrNotAnArray("environments")], errors);
    }

    [Fact]
    public void ARuntimeIndexWhoseEnvironmentsIsNoArrayRefusesItByTheHolder()
    {
        var result = RuntimeManifestParser.ParseIndex("""{ "environments": 3 }""");

        Assert.False(result.IsValid);
        Assert.Equal([FileProblems.MissingOrNotAnArray("environments")], result.Errors);
    }

    [Fact]
    public void ATopologyNestedPropertyThatIsNoArrayRefusesItByTheHolder()
    {
        var errors = Errors("""{ "environments": [ { "name": "tdd", "deployables": 7 } ] }""");

        Assert.Equal([FileProblems.NotAnArrayAt("environments[0].deployables")], errors);
    }

    [Fact]
    public void ARuntimeManifestPropertyThatIsNoArrayRefusesItByTheHolder()
    {
        var result = RuntimeManifestParser.ParseManifest("""{ "environment": "tdd", "nodes": 7 }""");

        Assert.False(result.IsValid);
        Assert.Contains(FileProblems.NotAnArrayAt("nodes"), result.Errors);
    }
}
