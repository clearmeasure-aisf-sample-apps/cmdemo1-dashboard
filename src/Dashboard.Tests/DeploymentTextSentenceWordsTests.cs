using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The words <see cref="DeploymentText"/> says in its sentence, pinned as one vocabulary: each word is a private
/// const beside <see cref="DeploymentText.WithWords"/>, <see cref="DeploymentText.AskedWords"/> and
/// <see cref="DeploymentText.StartedByWords"/>, and the rendered sentence of each state and the Title and SoFar
/// shapes are word for word what the page says. The app declares no <c>InternalsVisibleTo</c>, so the consts are
/// reached by reflection and pinned by their name and value.
/// </summary>
public class DeploymentTextSentenceWordsTests
{
    /// <summary>Friday noon, UTC: the moment the page is asked.</summary>
    private static readonly DateTimeOffset Now = new(2026, 10, 9, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A mark the test builds from its own words, its count and what the file says more.</summary>
    private static DeploymentMark Mark(string sentence, int? minutes, bool inFlight, string? detail = null) =>
        new("demo-ui", "ui", "uat", "2.4.43", DeploymentState.Executing, sentence, minutes, null, inFlight, OfSystem: false, detail);

    // -------------------------------------------------- the named words, pinned as one vocabulary

    /// <summary>
    /// Each word the sentence uses is a private const beside <see cref="DeploymentText.WithWords"/>: <see cref="DeploymentText.QueuedForWords"/>,
    /// <see cref="DeploymentText.DeployingLead"/>, <see cref="DeploymentText.ToWords"/>, <see cref="DeploymentText.InWords"/>,
    /// <see cref="DeploymentText.StateLead"/>, <see cref="DeploymentText.AgeLead"/>, <see cref="DeploymentText.ReachedWords"/>,
    /// <see cref="DeploymentText.FailedInWords"/>, <see cref="DeploymentText.CanceledInWords"/>, <see cref="DeploymentText.SoFarTail"/>,
    /// <see cref="DeploymentText.InFlightOpenParen"/>, <see cref="DeploymentText.InFlightCloseParen"/> and <see cref="DeploymentText.DetailSeparator"/>.
    /// Each is pinned by its name and value.
    /// </summary>
    [Fact]
    public void TheSentenceWordsAreNamedConsts()
    {
        AssertConstValue("QueuedForWords", " is queued for ");
        AssertConstValue("DeployingLead", "deploying ");
        AssertConstValue("ToWords", " to ");
        AssertConstValue("InWords", " in ");
        AssertConstValue("StateLead", ": ");
        AssertConstValue("AgeLead", " ");
        AssertConstValue("ReachedWords", " reached ");
        AssertConstValue("FailedInWords", " failed in ");
        AssertConstValue("CanceledInWords", " was canceled in ");
        AssertConstValue("SoFarTail", " so far");
        AssertConstValue("InFlightOpenParen", " (");
        AssertConstValue("InFlightCloseParen", ")");
        AssertCharConstValue("DetailSeparator", '\n');
    }

    /// <summary>Pins a string const by its name and value, reached by reflection.</summary>
    private static void AssertConstValue(string name, string expected)
    {
        var field = typeof(DeploymentText).GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral);
        Assert.Equal(typeof(string), field.FieldType);
        Assert.Equal(expected, field.GetValue(null));
    }

    /// <summary>Pins a char const by its name and value, reached by reflection.</summary>
    private static void AssertCharConstValue(string name, char expected)
    {
        var field = typeof(DeploymentText).GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral);
        Assert.Equal(typeof(char), field.FieldType);
        var value = field.GetValue(null);
        Assert.NotNull(value);
        Assert.Equal(expected, (char)value);
    }

    // ------------------------------------------ the rendered sentence of each state, word for word

    /// <summary>
    /// The sentence of a deployment in each state, with and without a finish time, is word for word what the
    /// page says: queued, executing, waiting (via <see cref="DeploymentWait.Asks"/>), succeeded, failed, canceled and
    /// the unknown state, each with and without a finish time.
    /// </summary>
    [Theory]
    [InlineData(DeploymentState.Queued, "queued", "demo-ui 2.4.43 is queued for uat")]
    [InlineData(DeploymentState.Executing, "executing", "deploying demo-ui 2.4.43 to uat")]
    [InlineData(DeploymentState.Waiting, "waiting", "demo-ui 2.4.43 waits for a sign-off in uat")]
    [InlineData(DeploymentState.Succeeded, "succeeded", "demo-ui 2.4.43 reached uat")]
    [InlineData(DeploymentState.Failed, "failed", "demo-ui 2.4.43 failed in uat")]
    [InlineData(DeploymentState.Canceled, "canceled", "demo-ui 2.4.43 was canceled in uat")]
    [InlineData(DeploymentState.Unknown, "paused", "demo-ui 2.4.43 in uat: paused")]
    public void TheSentenceOfEachStateIsWordForWord(DeploymentState state, string stateText, string sentence)
    {
        var deployment = new Deployment("demo-ui", "uat", "2.4.43", state, stateText, Now.AddMinutes(-10), null, null);
        Assert.Equal(sentence, DeploymentText.Sentence(deployment, Now));
    }

    /// <summary>
    /// The sentence of an ended deployment says the age: the finished time, five hours before the page is asked, is
    /// said as <c>5 h ago</c>, and the age the file gives is no age in the sentence of an unknown state or of a
    /// state in flight.
    /// </summary>
    [Theory]
    [InlineData(DeploymentState.Succeeded, "demo-ui 2.4.43 reached uat 5 h ago")]
    [InlineData(DeploymentState.Failed, "demo-ui 2.4.43 failed in uat 5 h ago")]
    [InlineData(DeploymentState.Canceled, "demo-ui 2.4.43 was canceled in uat 5 h ago")]
    public void AnEndedSentenceSaysTheAge(DeploymentState state, string sentence)
    {
        var deployment = new Deployment("demo-ui", "uat", "2.4.43", state, state.ToString().ToLowerInvariant(), Now.AddHours(-5), Now.AddHours(-5), null);
        Assert.Equal(sentence, DeploymentText.Sentence(deployment, Now));
    }

    /// <summary>
    /// A state the page does not know says the file's own word with no age, even when the file gives it an end:
    /// the age is no age in the sentence.
    /// </summary>
    [Theory]
    [InlineData("abandoned", "demo-ui 2.4.43 in uat: abandoned")]
    [InlineData("timed out", "demo-ui 2.4.43 in uat: timed out")]
    public void AnUnknownStateSaysTheFilesWordWithoutAnAge(string stateText, string sentence)
    {
        var deployment = new Deployment("demo-ui", "uat", "2.4.43", DeploymentState.Unknown, stateText, Now.AddHours(-2), Now.AddHours(-2), null);
        Assert.Equal(sentence, DeploymentText.Sentence(deployment, Now));
    }

    // -------------------------------------------------------- the Title and SoFar shapes

    /// <summary>
    /// The title of a mark that is in flight for three minutes says the sentence and the <c>so far</c> in
    /// parentheses: <c>deploying demo-ui 2.4.43 to uat (3 min so far)</c>.
    /// </summary>
    [Fact]
    public void ATitleInFlightSaysTheSentenceAndTheSoFarInParentheses() =>
        Assert.Equal(
            "deploying demo-ui 2.4.43 to uat (3 min so far)",
            DeploymentText.Title(Mark("deploying demo-ui 2.4.43 to uat", 3, inFlight: true)));

    /// <summary>
    /// The title of a mark that is in flight for no minute says the age of the minutes it has, which is one minute:
    /// <c>1 min so far</c>.
    /// </summary>
    [Fact]
    public void ATitleInFlightForNoMinuteSaysOneMinuteSoFar() =>
        Assert.Equal(
            "deploying demo-ui 2.4.43 to uat (1 min so far)",
            DeploymentText.Title(Mark("deploying demo-ui 2.4.43 to uat", 0, inFlight: true)));

    /// <summary>
    /// The title of a mark that ended says the sentence and nothing more: no <c>so far</c>, since there is no
    /// count to add it to.
    /// </summary>
    [Fact]
    public void ATitleOfWhatEndedSaysNoSoFar() =>
        Assert.Equal(
            "demo-ui 2.4.43 reached uat",
            DeploymentText.Title(Mark("demo-ui 2.4.43 reached uat", null, inFlight: false)));

    /// <summary>
    /// The title of a mark with a detail says the detail on its own line, and no <c>so far</c> when the mark is not
    /// in flight: the detail is the second line of the title.
    /// </summary>
    [Fact]
    public void ATitleWithADetailSaysTheDetailOnItsOwnLine()
    {
        Assert.Equal(
            "demo-ui 2.4.43 failed in uat 5 min ago\nstarted by jeffrey",
            DeploymentText.Title(Mark("demo-ui 2.4.43 failed in uat 5 min ago", 5, inFlight: false, detail: "started by jeffrey")));

        Assert.Equal(
            "demo-ui 2.4.43 waits for a sign-off in uat\nthe sign-off is with demo approvers",
            DeploymentText.Title(Mark("demo-ui 2.4.43 waits for a sign-off in uat", null, inFlight: true, detail: "the sign-off is with demo approvers")));
    }

    /// <summary>
    /// The <c>so far</c> of an age still running is the age and the tail, in the age's own unit and never less
    /// than a minute: the tail is the word the tail is, pinned here.
    /// </summary>
    [Theory]
    [InlineData(0, "1 min so far")]
    [InlineData(3, "3 min so far")]
    [InlineData(90, "1 h so far")]
    [InlineData(2880, "2 d so far")]
    public void TheSoFarSaysTheAgeAndTheTail(int minutes, string expected) =>
        Assert.Equal(expected, DeploymentText.SoFar(minutes));
}
