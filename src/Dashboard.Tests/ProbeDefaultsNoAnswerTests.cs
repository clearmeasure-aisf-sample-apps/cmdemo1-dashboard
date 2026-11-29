using Dashboard.Health;
using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The words a probe reports when its wait ends with nothing - <c>no answer</c> - named once on
/// <c>ProbeDefaults.NoAnswer</c> (#2455): the container-app answer, the runtime tile's facts and the timeout clause
/// (<c>ProbeDefaults.NoAnswerWithin</c>) used to type the phrase by hand, one copy each, and a rewording of one copy
/// could leave the other tiles describing the same silence in different words. <c>ProbeDefaults</c> is internal, and
/// <c>Dashboard.csproj</c> declares <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>, so the const and the method
/// are referenced directly.
/// </summary>
public class ProbeDefaultsNoAnswerTests
{
    /// <summary>The shape pin: <c>ProbeDefaults.NoAnswer</c> is a const, not a property or a read.</summary>
    [Fact]
    public void TheNoAnswerConstIsALiteral()
    {
        Assert.True(typeof(ProbeDefaults).GetField(nameof(ProbeDefaults.NoAnswer), BindingFlags.Public | BindingFlags.Static)!.IsLiteral, "NoAnswer is a const.");
    }

    [Fact]
    public void TheNoAnswerWordsAreThePhraseTheProbesSay()
    {
        Assert.Equal("no answer", ProbeDefaults.NoAnswer);
    }

    /// <summary>The timeout clause starts with the named words: the clause and the phrase cannot drift apart,
    /// because the clause is built from the phrase it names.</summary>
    [Fact]
    public void TheNoAnswerWithinClauseStartsWithTheNoAnswerWords()
    {
        var clause = ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(10));

        Assert.StartsWith(ProbeDefaults.NoAnswer, clause);
        Assert.Equal("no answer within 10 s", clause);
    }

    /// <summary>A silent container-app answer (no status, not opaque) says the named words, plain, after the grace.</summary>
    [Fact]
    public void ASilentContainerAppAnswerSaysTheNoAnswerWords()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        Assert.Equal(ProbeDefaults.NoAnswer, silent.SaidShort(waking: false));
    }

    /// <summary>The same silence while the app is still waking says the named words with <c>yet</c> after them.</summary>
    [Fact]
    public void AWakingContainerAppAnswerSaysTheNoAnswerWordsWithYet()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        Assert.Equal(ProbeDefaults.NoAnswer + " yet", silent.SaidShort(waking: true));
    }

    /// <summary>The tooltip sentence about a silent probe carries the named words in its silence arm, between the
    /// comma after the lead and the period before the detail.</summary>
    [Fact]
    public void ASilentContainerAppAnswersTooltipSaysTheNoAnswerWords()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero), Detail: "the network failed");

        var sentence = silent.SaidIn("10:00");

        Assert.Contains($", {ProbeDefaults.NoAnswer}.", sentence);
        Assert.Equal("Last probe 10:00: /healthz, no answer. the network failed", sentence);
    }

}
