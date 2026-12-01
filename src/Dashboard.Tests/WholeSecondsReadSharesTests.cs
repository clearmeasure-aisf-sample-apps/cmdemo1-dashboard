namespace Dashboard.Tests;

/// <summary>
/// The whole seconds the probe words say - <see cref="ProbeDefaults.NoAnswerWithin" />'s timeout and the
/// scale-to-zero grace in <see cref="ContainerAppText" />'s wake sentence - read the whole-number format through
/// <see cref="Shares.WholeFormat" />, not an inline <c>:0</c> interpolation format. Pinned here are the reads, the
/// away-from-zero rounding the <c>"0"</c> format gives (2.5 s reads 3 s, where <see cref="Math.Round(double)" />
/// would say 2), and the same words for a comma-decimal viewer.
/// </summary>
public class WholeSecondsReadSharesTests
{
    private const string WakeWords = "the page waits up to 90 seconds for its first answer";

    private static readonly ContainerAppTarget Declared =
        new(new Uri("https://ca-demo-tdd-ui.graybush-1.southcentralus.azurecontainerapps.io"), "/_healthcheck");

    /// <summary>Each reader says its seconds through <c>Shares.WholeFormat</c> and no longer spells <c>:0</c>.</summary>
    [Theory]
    [InlineData("Health/ProbeDefaults.cs")]
    [InlineData("Health/ContainerAppProbe.cs")]
    public void TheWholeSecondsReadTheFormatThroughShares(string file)
    {
        var source = File.ReadAllText(MarkupGuards.SourcePath(file));

        Assert.Contains("TotalSeconds.ToString(Shares.WholeFormat, CultureInfo.InvariantCulture)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("TotalSeconds:0}", source, StringComparison.Ordinal);
    }

    /// <summary>Half a second rounds away from zero: 2.5 s reads 3 s, and 3.5 s reads 4 s.</summary>
    [Fact]
    public void HalfASecondRoundsAwayFromZero()
    {
        Assert.Equal("no answer within 3 s", ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5)));
        Assert.Equal("no answer within 4 s", ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(3.5)));
    }

    /// <summary>A comma-decimal viewer reads the same timeout and the same grace.</summary>
    [Fact]
    public void AGermanViewerReadsTheSameWholeSeconds() =>
        ViewerCulture.German(() =>
        {
            Assert.Equal("no answer within 10 s", ProbeDefaults.NoAnswerWithin(ProbeDefaults.DefaultTimeout));
            Assert.Equal("no answer within 3 s", ProbeDefaults.NoAnswerWithin(TimeSpan.FromSeconds(2.5)));
            Assert.Contains(WakeWords, Waking(), StringComparison.Ordinal);
        });

    /// <summary>The invariant reader reads the grace as ninety whole seconds.</summary>
    [Fact]
    public void TheInvariantViewerReadsNinetySeconds() =>
        ViewerCulture.Invariant(() => Assert.Contains(WakeWords, Waking(), StringComparison.Ordinal));

    private static string Waking() =>
        ContainerAppText.Title("ui", Declared, new ContainerAppStatus(ContainerAppState.Waking), TimeZoneInfo.Utc);
}
