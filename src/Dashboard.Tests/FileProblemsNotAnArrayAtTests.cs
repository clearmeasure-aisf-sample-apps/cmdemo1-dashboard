using static Dashboard.Tests.TopologyReading;

namespace Dashboard.Tests;

/// <summary>
/// The runtime readers' refusals of an entry that is not a JSON array, <c>{place}: not an array.</c> and
/// <c>{place}: missing or not an array.</c>, held once in <see cref="FileProblems.NotAnArrayAt" /> and
/// <see cref="FileProblems.MissingOrNotAnArray" /> instead of typed out by <see cref="TopologyParser" /> and
/// <see cref="RuntimeManifestParser" /> (#3096). The words are pinned here so the holder cannot be reworded quietly,
/// and both readers' refusals are walked through to show they still say them, in the words the page has always shown.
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
        var errors = Errors("""{ "environments": 7 }""");

        Assert.Equal([FileProblems.MissingOrNotAnArray("environments")], errors);
    }

    [Fact]
    public void ARuntimeIndexWhoseEnvironmentsIsNoArrayRefusesItByTheHolder()
    {
        var result = RuntimeManifestParser.ParseIndex("""{ "environments": {} }""");

        Assert.False(result.IsValid);
        Assert.Equal([FileProblems.MissingOrNotAnArray("environments")], result.Errors);
    }

    [Fact]
    public void ATopologyNestedListThatIsNoArrayRefusesItByTheHolder()
    {
        var errors = Errors("""{ "environments": [ { "name": "tdd", "deployables": 3 } ] }""");

        Assert.Equal([FileProblems.NotAnArrayAt("environments[0].deployables")], errors);
    }

    [Fact]
    public void ARuntimeManifestListThatIsNoArrayRefusesItByTheHolder()
    {
        var result = RuntimeManifestParser.ParseManifest("""{ "environment": "tdd", "regions": {} }""");

        Assert.False(result.IsValid);
        Assert.Equal([FileProblems.NotAnArrayAt("regions")], result.Errors);
    }
}
