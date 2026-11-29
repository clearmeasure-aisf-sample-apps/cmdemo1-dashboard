using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The words a probe reports when its wait ends with nothing - <c>no answer</c> - named once on
/// <c>ProbeDefaults.NoAnswer</c> (#2455): the container-app answer, the runtime tile's facts and the timeout clause
/// (<c>ProbeDefaults.NoAnswerWithin</c>) used to type the phrase by hand, one copy each, and a rewording of one copy
/// could leave the other tiles describing the same silence in different words. The class that holds it,
/// <c>ProbeDefaults</c>, is internal to an app that declares no <c>InternalsVisibleTo</c>, so the test reaches the
/// const and the method by name, the way <see cref="ProbeDefaultsNotReadableTests" /> does.
/// </summary>
public class ProbeDefaultsNoAnswerTests
{
    private static Type ProbeDefaultsType =>
        typeof(NodeProber).Assembly.GetType("Dashboard.Health.ProbeDefaults", throwOnError: true)!;

    /// <summary>The internal <c>Dashboard.Health.ProbeDefaults.NoAnswer</c> const, reached by name.</summary>
    private static string NoAnswer()
    {
        var field = ProbeDefaultsType.GetField("NoAnswer", BindingFlags.Public | BindingFlags.Static)!;
        Assert.True(field.IsLiteral, "NoAnswer is a const.");
        return (string)field.GetRawConstantValue()!;
    }

    /// <summary>The internal <c>ProbeDefaults.NoAnswerWithin</c> method, invoked by name.</summary>
    private static string NoAnswerWithin(TimeSpan timeout) =>
        (string)ProbeDefaultsType.GetMethod("NoAnswerWithin", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [timeout])!;

    [Fact]
    public void TheNoAnswerWordsAreThePhraseTheProbesSay()
    {
        Assert.Equal("no answer", NoAnswer());
    }

    /// <summary>The timeout clause starts with the named words: the clause and the phrase cannot drift apart,
    /// because the clause is built from the phrase it names.</summary>
    [Fact]
    public void TheNoAnswerWithinClauseStartsWithTheNoAnswerWords()
    {
        var clause = NoAnswerWithin(TimeSpan.FromSeconds(10));

        Assert.StartsWith(NoAnswer(), clause);
        Assert.Equal("no answer within 10 s", clause);
    }

    /// <summary>A silent container-app answer (no status, not opaque) says the named words, plain, after the grace.</summary>
    [Fact]
    public void ASilentContainerAppAnswerSaysTheNoAnswerWords()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        Assert.Equal(NoAnswer(), silent.SaidShort(waking: false));
    }

    /// <summary>The same silence while the app is still waking says the named words with <c>yet</c> after them.</summary>
    [Fact]
    public void AWakingContainerAppAnswerSaysTheNoAnswerWordsWithYet()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero));

        Assert.Equal(NoAnswer() + " yet", silent.SaidShort(waking: true));
    }

    /// <summary>The tooltip sentence about a silent probe carries the named words in their silence arm, between the
    /// comma after the lead and the period before the detail.</summary>
    [Fact]
    public void ASilentContainerAppAnswersTooltipSaysTheNoAnswerWords()
    {
        var silent = new ContainerAppAnswer("/healthz", true, null, false, null, new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero), Detail: "the network failed");

        var sentence = silent.SaidIn("10:00");

        Assert.Contains($", {NoAnswer()}.", sentence);
        Assert.Equal("Last probe 10:00: /healthz, no answer. the network failed", sentence);
    }

}
