using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The 2xx window, owned by <see cref="ContainerAppProbe.IsSuccess" />: the probe's named rule, and the two reads
/// that read it rather than retype it - <see cref="OptionalRead.StatusGated{T}" /> (only a 2xx answer is read) and
/// <see cref="PinnedVersionsReader" /> (the versions file and the Kustomize pin are parsed only on a 2xx). The window
/// is pinned here against the one owner, so a change to one copy cannot drift from the other: the rule the probe
/// reads as a success is the rule every status-gated read in the Health namespace reads.
/// <para>
/// Nothing here reaches a network: every answer is one the test hands back, and every moment is one the test brings.
/// </para>
/// </summary>
public class SuccessWindowOwnershipTests
{
    private static readonly Uri Address =
        new("https://raw.githubusercontent.com/example-org/demo-system/main/environments/tdd/versions.json");

    // ----- the one owner

    /// <summary>The window the probe reads as a success: its inside is in, its edges and everything past are out.</summary>
    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    [InlineData(299)]
    public void TheProbeReadsTheWindowAsASuccess(int status) => Assert.True(ContainerAppProbe.IsSuccess(status));

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    [InlineData(304)]
    [InlineData(404)]
    [InlineData(503)]
    public void TheProbeReadsPastTheWindowAsNoSuccess(int status) => Assert.False(ContainerAppProbe.IsSuccess(status));

    // ----- StatusGated reads the same window

    /// <summary>For every status, the status-gated read reads exactly the window the probe names: the two agree, so
    /// one copy of the 2xx rule is not retyped beside the other.</summary>
    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    [InlineData(299)]
    [InlineData(199)]
    [InlineData(300)]
    [InlineData(304)]
    [InlineData(404)]
    [InlineData(503)]
    public void TheStatusGatedRuleReadsTheWindowTheProbeNames(int status) =>
        Assert.Equal(ContainerAppProbe.IsSuccess(status), OptionalRead.StatusGated((_, _) => "read").Reads(status));

    // ----- the reader reads the same window

    /// <summary>A 204 with a valid body is a 2xx, so the reader parses it: the window the probe names lets the answer
    /// through, and the file it holds is read.</summary>
    [Fact]
    public async Task AReaderAnsweredNoContentWithAValidBodyParsesIt()
    {
        var reader = new PinnedVersionsReader(new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NoContent, """{ "ui": "2.4.7" }"""))), new SignallingTimeProvider());

        var pinned = await reader.ReadAsync(Address, CancellationToken.None);

        Assert.Equal(PinnedVersionsState.Read, pinned.State);
        Assert.Null(pinned.Detail);
        Assert.Equal("2.4.7", pinned.Of("ui"));
    }

    /// <summary>A 302 is past the window, so the reader does not parse it: it is Unavailable, with the status it said.</summary>
    [Fact]
    public async Task AReaderAnsweredFoundIsUnavailableSayingTheStatus()
    {
        var reader = new PinnedVersionsReader(new HttpClient(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.Found))), new SignallingTimeProvider());

        var pinned = await reader.ReadAsync(Address, CancellationToken.None);

        Assert.Equal(PinnedVersionsState.Unavailable, pinned.State);
        Assert.Equal("the server answered HTTP 302", pinned.Detail);
    }
}
