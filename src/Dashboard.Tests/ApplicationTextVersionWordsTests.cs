using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The words of <see cref="ApplicationText.VersionLine" /> and <see cref="ApplicationText.VersionTitle" /> as the
/// refactoring gave them one owner each: the three lines and the three tooltips pinned exactly, the twice-typed
/// lead of the two no-node tooltips held by the private <c>NoNodeReported</c> helper, and the two version-line
/// tails joined with the owner's <c>CardParts.PartSeparator</c> rather than a second quoted <c>", "</c>.
/// </summary>
public class ApplicationTextVersionWordsTests
{
    // ---------------------------------------------------------------- the version line, pinned

    /// <summary>The three arms of <see cref="ApplicationText.VersionLine" />, each pinned to the exact line the view
    /// shows: the unknown version, the one a node runs and the one the environment pins - the whitespace of a blank
    /// version kept, since the line says the word as it stands.</summary>
    [Fact]
    public void TheThreeLinesOfTheVersionLineArePinnedExactly()
    {
        Assert.Equal("The version of ui is not known yet.", ApplicationText.VersionLine("ui", null));
        Assert.Equal("Version 1.0.42, as it runs", ApplicationText.VersionLine("ui", new ApplicationVersion("1.0.42", Runs: true)));
        Assert.Equal("Version 1.0.42, as pinned", ApplicationText.VersionLine("ui", new ApplicationVersion("1.0.42", Runs: false)));

        // The whitespace about a version is kept as it stands: the line is the lead, the version's word, the
        // separator and the tail, so a version that arrives with spaces about it comes out with them.
        Assert.Equal("Version  1.0.42 , as it runs", ApplicationText.VersionLine("ui", new ApplicationVersion(" 1.0.42 ", Runs: true)));
        Assert.Equal("Version , as pinned", ApplicationText.VersionLine("ui", new ApplicationVersion(string.Empty, Runs: false)));
    }

    /// <summary>Both of the version line's tails are joined to the version with the owner's
    /// <see cref="CardParts.PartSeparator" />: the line is the version lead, the version as it stands, the owner's
    /// separator and the tail, word for word.</summary>
    [Fact]
    public void TheTailsOfTheVersionLineStartWithThePartSeparator()
    {
        var running = ApplicationText.VersionLine("ui", new ApplicationVersion("1.0.42", Runs: true));
        var pinned = ApplicationText.VersionLine("ui", new ApplicationVersion("1.0.42", Runs: false));

        Assert.StartsWith("Version 1.0.42" + CardParts.PartSeparator + "as it runs", running, StringComparison.Ordinal);
        Assert.StartsWith("Version 1.0.42" + CardParts.PartSeparator + "as pinned", pinned, StringComparison.Ordinal);
        Assert.EndsWith(CardParts.PartSeparator + "as it runs", running, StringComparison.Ordinal);
        Assert.EndsWith(CardParts.PartSeparator + "as pinned", pinned, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- the version title, pinned

    /// <summary>The three arms of <see cref="ApplicationText.VersionTitle" />, each pinned to the exact tooltip the
    /// view shows: no node spoke and the environment pins none, a node spoke, and no node spoke but the pin stands.</summary>
    [Fact]
    public void TheThreeTooltipsOfTheVersionTitleArePinnedExactly()
    {
        Assert.Equal(
            "No node of ui in uat reported a version, and the environment pins none: no diagram is asked for.",
            ApplicationText.VersionTitle("ui", "uat", null));
        Assert.Equal(
            "The version a node of ui in uat reported; the primary's when the nodes run several.",
            ApplicationText.VersionTitle("ui", "uat", new ApplicationVersion("1.0.42", Runs: true)));
        Assert.Equal(
            "No node of ui in uat reported a version: this is the one the environment pins in Git.",
            ApplicationText.VersionTitle("ui", "uat", new ApplicationVersion("1.0.42", Runs: false)));
    }

    /// <summary>The two no-node tooltips are one lead and two endings: both start with the same words, so a
    /// rewording of the lead cannot drift between the arms, and the lead is the helper's, not a second inline copy.</summary>
    [Fact]
    public void TheTwoNoNodeTooltipsShareOneLead()
    {
        const string lead = "No node of ui in uat reported a version";
        var pinsNone = ApplicationText.VersionTitle("ui", "uat", null);
        var pinned = ApplicationText.VersionTitle("ui", "uat", new ApplicationVersion("1.0.42", Runs: false));

        Assert.StartsWith(lead, pinsNone, StringComparison.Ordinal);
        Assert.StartsWith(lead, pinned, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- the one owner, checked by reflection

    private static FieldInfo PrivateConst(Type type, string name) =>
        type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The three new words are compile-time consts next to <c>ProcessWord</c> and <c>EntryWord</c>, holding
    /// the words the lines say.</summary>
    [Theory]
    [InlineData("VersionLead", "Version ")]
    [InlineData("AsItRunsWords", "as it runs")]
    [InlineData("AsPinnedWords", "as pinned")]
    public void TheVersionWordsAreConstsHoldingTheWordsTheLinesSay(string name, string word)
    {
        var field = PrivateConst(typeof(ApplicationText), name);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"ApplicationText.{name} is a compile-time const.");
        Assert.Equal(word, field.GetValue(null));
    }

    /// <summary>The twice-typed lead has one owner: the private <c>NoNodeReported</c> helper of
    /// <see cref="ApplicationText" /> says it, and the source of the file holds no second quoted copy of the
    /// lead's closing word pair.</summary>
    [Fact]
    public void TheNoNodeLeadIsSaidByOnePrivateHelper()
    {
        var method = typeof(ApplicationText).GetMethod("NoNodeReported", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("NoNodeReported must be a private static method of ApplicationText.");

        Assert.Equal("No node of ui in uat reported a version", (string?)method.Invoke(null, ["ui", "uat"]));

        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", "ApplicationView.cs"));
        Assert.DoesNotContain("No node of {deployable} in {environment} reported a version,", source, StringComparison.Ordinal);
    }
}
