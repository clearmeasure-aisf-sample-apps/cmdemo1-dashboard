namespace Dashboard.Tests;

/// <summary>
/// The two whole-second waits the dashboard says, <see cref="ProbeDefaults.NoAnswerWithin" /> (the probe timeout)
/// and <see cref="ContainerAppText" />'s wake sentence (the scale-to-zero grace), write their seconds through
/// <see cref="Shares.WholeFormat" /> instead of an inline <c>:0</c> interpolation format. Pinned here are the
/// alias, the absence of the inline format, the away-from-zero rounding and the words a comma-decimal viewer reads.
/// </summary>
public class WholeSecondsReadSharesTests
{
    private static readonly ContainerAppTarget Declared =
        new(new Uri("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io"), "/_healthcheck");

    /// <summary>Each reader writes its seconds through <c>Shares.WholeFormat</c> and no longer spells <c>:0}</c>.</summary>
    [Theory]
    [InlineData("Health/ProbeDefaults.cs")]
    [InlineData("Health/ContainerAppProbe.cs")]
    public void TheWholeSecondsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("Shares.WholeFormat", source, StringComparison.Ordinal);
        Assert.DoesNotContain("TotalSeconds:0}", source, StringComparison.Ordinal);
    }

    /// <summary>The "0" format rounds half away from zero: 2.5 s reads 3 s, not the 2 s banker's rounding gives.</summary>
    [Fact]
    public void AHalfSecondTimeoutRoundsAwayFromZero() =>
        Assert.Equal("no answer within 3 s", ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5)));

    /// <summary>A comma-decimal viewer reads the same timeout as the invariant reader.</summary>
    [Fact]
    public void AGermanViewerReadsTheSameTimeout() =>
        ViewerCulture.German(() =>
        {
            Assert.Equal("no answer within 10 s", ProbeDefaults.NoAnswerWithin(ProbeDefaults.DefaultTimeout));
            Assert.Equal("no answer within 3 s", ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5)));
        });

    /// <summary>A comma-decimal viewer reads the wake sentence's grace as the same 90 whole seconds.</summary>
    [Theory]
    [InlineData(ContainerAppState.Probing)]
    [InlineData(ContainerAppState.Waking)]
    public void AGermanViewerReadsTheGraceInWholeSeconds(ContainerAppState state) =>
        ViewerCulture.German(() =>
        {
            var title = ContainerAppText.Title("ui", Declared, new ContainerAppStatus(state), TimeZoneInfo.Utc);

            Assert.Contains(
                "An app that scaled to zero starts on the first request: the page waits up to 90 seconds for its first answer",
                title, StringComparison.Ordinal);
        });
}
