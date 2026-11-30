namespace Dashboard.Tests;

/// <summary>
/// The dashboard's en-dash "no value" mark has one owner: <see cref="RuntimePayloadBuilder.NoNumber" />. The
/// database list (<see cref="DatabaseText.NotSaid" />) and the availability line's zero-report answer
/// (<see cref="AvailabilityText.Percent" />) read it as aliases instead of typing the en-dash by hand, so a
/// change to the mark in one place cannot quietly split the pages. The mark is U+2013 EN DASH, distinct from the
/// em-dash empty-cell mark <see cref="TargetStatus.NotGiven" /> (#2410).
/// </summary>
public class EnDashMarkOwnershipTests
{
    /// <summary>The owner is the en-dash it has always been.</summary>
    [Fact]
    public void TheRuntimePayloadBuilderOwnsTheEnDash() =>
        Assert.Equal("\u2013", RuntimePayloadBuilder.NoNumber);

    /// <summary>Every page reads the one owner, so the marks cannot drift apart.</summary>
    [Fact]
    public void EveryPageReadsTheOneOwner()
    {
        Assert.Equal(RuntimePayloadBuilder.NoNumber, DatabaseText.NotSaid);
        Assert.Equal(RuntimePayloadBuilder.NoNumber, AvailabilityText.Percent(new HealthWindow(0, 0)));
    }

    /// <summary>The en-dash "no value" mark is not the em-dash empty-cell mark, so the two are never merged by accident.</summary>
    [Fact]
    public void TheEnDashIsNotTheEmptyCellEmDash() =>
        Assert.NotEqual(TargetStatus.NotGiven, RuntimePayloadBuilder.NoNumber);
}
