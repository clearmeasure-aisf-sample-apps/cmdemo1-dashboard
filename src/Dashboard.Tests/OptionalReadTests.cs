using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The two status rules of <see cref="OptionalRead{T}" /> (made by <see cref="OptionalRead" />), pinned directly: the status-gated rule reads only a 2xx
/// answer, the status-agnostic rule reads every answer the browser read. The parse delegate is the one given.
/// </summary>
public class OptionalReadTests
{
    private static string? Echo(string? body, DateTimeOffset _) => body;

    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    [InlineData(299)]
    public void TheStatusGatedRuleReadsA2xxAnswer(int status) =>
        Assert.True(OptionalRead.StatusGated(Echo).Reads(status));

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    [InlineData(404)]
    [InlineData(503)]
    public void TheStatusGatedRuleDoesNotReadAnyOtherStatus(int status) =>
        Assert.False(OptionalRead.StatusGated(Echo).Reads(status));

    [Theory]
    [InlineData(200)]
    [InlineData(404)]
    [InlineData(503)]
    public void TheAnyStatusRuleReadsEveryStatus(int status) =>
        Assert.True(OptionalRead.AnyStatus(Echo).Reads(status));

    [Fact]
    public void TheParseIsTheDelegateGiven()
    {
        Assert.Equal("body", OptionalRead.StatusGated(Echo).Parse("body", DateTimeOffset.UnixEpoch));
        Assert.Equal("body", OptionalRead.AnyStatus(Echo).Parse("body", DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void TheSpecCarriesAValueTypeResult()
    {
        var length = OptionalRead.StatusGated((body, _) => body?.Length ?? 0);

        Assert.Equal(4, length.Parse("body", DateTimeOffset.UnixEpoch));
        Assert.True(length.Reads(200));
        Assert.False(length.Reads(404));
    }

    [Fact]
    public void FromReturnsTheParsedValueForAReadable2xxAnswer()
    {
        var readAt = DateTimeOffset.UnixEpoch;
        var spec = OptionalRead.StatusGated((body, when) => $"read:{body}:{when.ToUnixTimeSeconds()}");
        var outcome = ProbeTransport.Outcome.Answer(200, "body");

        Assert.Equal($"read:body:{readAt.ToUnixTimeSeconds()}", spec.From(outcome, readAt));
    }

    [Fact]
    public void FromReturnsDefaultOnAFailedOutcome()
    {
        var spec = OptionalRead.AnyStatus((body, _) => "parsed");
        var outcome = ProbeTransport.Outcome.OfFailure(ProbeFailureKind.Timeout, "no answer");

        Assert.Null(spec.From(outcome, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void FromReturnsDefaultWhenTheStatusRuleDoesNotAcceptTheStatus()
    {
        var spec = OptionalRead.StatusGated((body, _) => "parsed");
        var outcome = ProbeTransport.Outcome.Answer(503, "body");

        Assert.Null(spec.From(outcome, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void FromReturnsNullForAFailedOutcomeUnderEitherRule()
    {
        var outcome = ProbeTransport.Outcome.OfFailure(ProbeFailureKind.Timeout, "x");

        Assert.Null(OptionalRead.StatusGated(Echo).From(outcome, DateTimeOffset.UnixEpoch));
        Assert.Null(OptionalRead.AnyStatus(Echo).From(outcome, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void FromFoldsANon2xxAnswerToNullUnderTheStatusGatedRuleAndToTheParsedBodyUnderTheAnyStatusRule()
    {
        var outcome = ProbeTransport.Outcome.Answer(404, "body");

        Assert.Null(OptionalRead.StatusGated(Echo).From(outcome, DateTimeOffset.UnixEpoch));
        Assert.Equal("body", OptionalRead.AnyStatus(Echo).From(outcome, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void FromFoldsA2xxAnswerToTheParsedBodyWithTheReadAtPassedThrough()
    {
        var readAt = DateTimeOffset.UnixEpoch;
        var spec = OptionalRead.StatusGated((body, when) => $"read:{body}:{when.ToUnixTimeSeconds()}");
        var outcome = ProbeTransport.Outcome.Answer(200, "body");

        Assert.Equal($"read:body:{readAt.ToUnixTimeSeconds()}", spec.From(outcome, readAt));
    }

    [Fact]
    public void FromFoldsA503AnswerToTheParsedBodyUnderTheAnyStatusRule()
    {
        var outcome = ProbeTransport.Outcome.Answer(503, "body");

        Assert.Equal("body", OptionalRead.AnyStatus(Echo).From(outcome, DateTimeOffset.UnixEpoch));
    }
}
