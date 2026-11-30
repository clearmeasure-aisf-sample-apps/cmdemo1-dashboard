namespace Dashboard.Tests;

/// <summary>
/// The one home the page answers the four questions of a state of a deployment from - whether it has not ended,
/// where it stands among the marks, the word of its dot and the kind of sentence it says of it - pinned row by row:
/// the six named states and the one the page does not name each in their own row, and a number the page has no word
/// for in the row of the one it does not name with an end, since such a number is a deployment that ended.
/// <para>
/// These tests call the two statics of <c>DeploymentStateInfo</c> (<c>Of</c> and <c>InFlight</c>) by name, as the
/// health-helper guard in <see cref="HealthHelperCoverageTests" /> requires, and say what each one answers for a
/// state a viewer would recognise from the shipped fixtures. The flight, the sentence kind and the place are said as
/// the words they stand under (<c>Always</c>, <c>ByEnd</c>, <c>Ended</c>, <c>FileWord</c>, <c>Waiting</c> ...), since
/// the two enums the row is built of are internal to the app and the test reaches the row's answers as the words they
/// are written in. The order the marks come in and the places themselves are pinned separately in
/// <see cref="DeploymentStateRankEdgeCaseTests" /> and <see cref="MarkPlaceOrderEdgeCaseTests" />; the flight and the
/// marking at the ends of the clock in <see cref="DeploymentBoundaryEdgeCaseTests" />. This file pins the table the
/// four answers are said from, row by row.
/// </para>
/// <para>
/// Nothing here reaches the network or asks the clock: every moment is one the test supplies.
/// </para>
/// </summary>
public class DeploymentStateInfoTests
{
    /// <summary>Five minutes before the page is asked: when a deployment that ended ended.</summary>
    private static readonly DateTimeOffset Ended = new(2026, 10, 8, 4, 18, 0, TimeSpan.Zero);

    // ----- the row a state stands in, row by row

    /// <summary>Every one of the seven states a deployment can stand in has a row of its own: its flight (the three
    /// in flight fly whatever the end says, the three that ended are ended whatever the end says, the one the page
    /// does not name flies by its end), its place among the marks (the one the page does not name stands where its
    /// flight puts it, so its place is left open), the word of its dot and the kind of sentence the page says of it.</summary>
    [Theory]
    [InlineData(DeploymentState.Queued, "Always", "Queued", "queued", "Queued")]
    [InlineData(DeploymentState.Executing, "Always", "Executing", "executing", "Executing")]
    [InlineData(DeploymentState.Waiting, "Always", "Waiting", "waiting", "Waiting")]
    [InlineData(DeploymentState.Succeeded, "Never", "Succeeded", "ended", "Ended")]
    [InlineData(DeploymentState.Failed, "Never", "Failed", "ended", "Ended")]
    [InlineData(DeploymentState.Canceled, "Never", "Canceled", "ended", "Ended")]
    [InlineData(DeploymentState.Unknown, "ByEnd", null, "ended", "FileWord")]
    public void EachStateStandsInItsOwnRow(
        DeploymentState state,
        string flight,
        string? place,
        string shape,
        string sentence)
    {
        var info = DeploymentStateInfo.Of(state);

        Assert.Equal(flight, info.Flight.ToString());
        Assert.Equal(place, info.Place?.ToString());
        Assert.Equal(shape, info.Shape);
        Assert.Equal(sentence, info.Sentence.ToString());
    }

    /// <summary>The six named states each carry the place they stand in among the marks, and the one the page does
    /// not name carries no place of its own: its place depends on its flight and is resolved where the rank is said,
    /// not in the row.</summary>
    [Theory]
    [InlineData(DeploymentState.Queued, true)]
    [InlineData(DeploymentState.Executing, true)]
    [InlineData(DeploymentState.Waiting, true)]
    [InlineData(DeploymentState.Succeeded, true)]
    [InlineData(DeploymentState.Failed, true)]
    [InlineData(DeploymentState.Canceled, true)]
    [InlineData(DeploymentState.Unknown, false)]
    public void TheOneThePageDoesNotNameCarriesNoPlaceOfItsOwn(DeploymentState state, bool hasPlace) =>
        Assert.Equal(hasPlace, DeploymentStateInfo.Of(state).Place is not null);

    /// <summary>The dot the row carries is one of the four words the page draws a mark with - and the word of a state
    /// that ended, of the one the page does not name and of a number it has no word for, is the word of what ended.</summary>
    [Theory]
    [InlineData(DeploymentState.Queued, "queued")]
    [InlineData(DeploymentState.Executing, "executing")]
    [InlineData(DeploymentState.Waiting, "waiting")]
    [InlineData(DeploymentState.Succeeded, "ended")]
    [InlineData(DeploymentState.Failed, "ended")]
    [InlineData(DeploymentState.Canceled, "ended")]
    [InlineData(DeploymentState.Unknown, "ended")]
    [InlineData((DeploymentState)7, "ended")]
    [InlineData((DeploymentState)(-1), "ended")]
    public void TheRowCarriesTheDotWordOfTheState(DeploymentState state, string shape) =>
        Assert.Equal(shape, DeploymentStateInfo.Of(state).Shape);

    // ----- the flight the row answers, by the end the file gives

    /// <summary>The flight a state answers for the end the file gives it: the three in flight fly whatever the end
    /// says, the three that ended are ended whatever the end says, the one the page does not name flies while the
    /// file gives it no end and is ended once it does, and a number the page has no word for is ended whatever the
    /// file gives it.</summary>
    [Theory]
    [InlineData(DeploymentState.Queued, null, true)]
    [InlineData(DeploymentState.Queued, true, true)]
    [InlineData(DeploymentState.Executing, null, true)]
    [InlineData(DeploymentState.Executing, true, true)]
    [InlineData(DeploymentState.Waiting, null, true)]
    [InlineData(DeploymentState.Waiting, true, true)]
    [InlineData(DeploymentState.Succeeded, null, false)]
    [InlineData(DeploymentState.Succeeded, true, false)]
    [InlineData(DeploymentState.Failed, null, false)]
    [InlineData(DeploymentState.Failed, true, false)]
    [InlineData(DeploymentState.Canceled, null, false)]
    [InlineData(DeploymentState.Canceled, true, false)]
    [InlineData(DeploymentState.Unknown, null, true)]
    [InlineData(DeploymentState.Unknown, true, false)]
    [InlineData((DeploymentState)7, null, false)]
    [InlineData((DeploymentState)7, true, false)]
    [InlineData((DeploymentState)(-1), null, false)]
    [InlineData((DeploymentState)(-1), true, false)]
    public void TheRowAnswersTheFlightForTheEndTheFileGivesIt(
        DeploymentState state,
        bool? finished,
        bool inFlight)
    {
        var end = finished is true ? (DateTimeOffset?)Ended : null;

        Assert.Equal(inFlight, DeploymentStateInfo.InFlight(state, end));
    }

    /// <summary>A number the page has no word for stands in the row of the one it does not name with an end - never
    /// flying, ending where the unknown one ends, with the dot of what ended and the sentence of the file's own word:
    /// the same answers, whatever the number stands on.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void ANumberThePageHasNoWordForStandsInTheEndedUnknownRow(int number)
    {
        var state = (DeploymentState)number;

        var info = DeploymentStateInfo.Of(state);

        Assert.Equal("Never", info.Flight.ToString());
        Assert.Null(info.Place);
        Assert.Equal(DeploymentText.EndedShape, info.Shape);
        Assert.Equal("FileWord", info.Sentence.ToString());
        Assert.False(DeploymentStateInfo.InFlight(state, null));
        Assert.False(DeploymentStateInfo.InFlight(state, Ended));
    }
}
