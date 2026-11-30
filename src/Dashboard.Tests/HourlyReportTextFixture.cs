using System.Globalization;

namespace Dashboard.Tests;

/// <summary>
/// The one home of the words the hourly health report's tooltip says, so the five test files that pin the tooltip
/// build their expected sentence from the same words instead of retyping them. Production keeps these sentences in
/// its private <c>HourlyReportWords</c> (the intro and the report sentences) and in <see cref="AvailabilityText.Note" /> (the note); this fixture is the tests' copy of those words, and the note is pinned against the
/// production const so the two cannot drift apart.
/// <para>
/// <see cref="HealthHelperCoverageTests" /> keeps one assertion of the whole tooltip to the letter, pinning the
/// words the fixture stands on, so the fixture cannot quietly redefine them.
/// </para>
/// </summary>
internal static class HourlyReportTextFixture
{
    /// <summary>What the hourly report is; said first, always. The one owner of the intro's words, read by the
    /// tests that pin the tooltip rather than retyping the sentence in each of them.</summary>
    public const string Intro =
        "Once an hour the pipeline's runbook \"Health report\" in Octopus Deploy asks the app whether it answers, "
        + "also while no page is open: the history, under the page's own probe.";

    /// <summary>The sentence no tooltip leaves out - that these are hourly checks of the pipeline and not
    /// continuous monitoring. The word the page itself says; <see cref="AvailabilityText.Note" /> is the production
    /// owner and is pinned against this fixture's copy, so the tooltip and the availability line cannot drift apart.</summary>
    public const string Note = "Hourly checks by the pipeline, not continuous monitoring.";

    /// <summary>What the box says of a result older than the two hours: that no report is the newest, so the box
    /// stops talking about the app. The tail a stale report sentence hangs after.</summary>
    public const string NoRecentCheck =
        "none in the last two hours, so the box says no recent hourly check";

    /// <summary>
    /// The newest report while it is still news: <c>The last report that asked it ended {when} and found it
    /// {word}.</c>
    /// </summary>
    public static string Report(string when, string word) =>
        string.Format(CultureInfo.InvariantCulture, "The last report that asked it ended {0} and found it {1}.", when, word);

    /// <summary>
    /// The newest report once it is no longer news: <c>The last report that asked it ended {when} and found it
    /// {word}: {no recent check}.</c>
    /// </summary>
    public static string Stale(string when, string word) =>
        string.Format(CultureInfo.InvariantCulture, "The last report that asked it ended {0} and found it {1}: {2}.", when, word, NoRecentCheck);
}
