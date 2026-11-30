using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The ownership #2854 asks for: <see cref="ContainerAppProbe.HealthyWord" /> reads
/// <see cref="HealthClassifier.HealthyWord" />, so the probe's payload word is the dashboard's healthy badge word
/// by construction. The constant is still an internal const with value <c>"Healthy"</c>, but its source is the
/// classifier, not a second spelling of the literal.
/// <para>
/// The constants are internal and the app declares no <c>InternalsVisibleTo</c>, so the words are read by
/// reflection under their own names, in the style of <c>ContainerAppHealthyWordAgreementTests</c> and
/// <c>BadgeWordOwnershipTests</c>.
/// </para>
/// </summary>
public class ContainerAppHealthyWordOwnerTests
{
    /// <summary>The probe's <c>HealthyWord</c>, reached by reflection under its own name.</summary>
    private static (bool IsLiteral, bool IsAssembly, string? Value) ProbeHealthyWord()
    {
        var field = typeof(Dashboard.Health.ContainerAppProbe).GetField("HealthyWord", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return (field!.IsLiteral, field.IsAssembly, field.GetRawConstantValue() as string);
    }

    /// <summary>The classifier's <c>HealthyWord</c>, reached by reflection under its own name.</summary>
    private static (bool IsLiteral, bool IsAssembly, string? Value) ClassifierHealthyWord()
    {
        var field = typeof(Dashboard.Health.HealthClassifier).GetField("HealthyWord", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return (field!.IsLiteral, field.IsAssembly, field.GetRawConstantValue() as string);
    }

    /// <summary>
    /// The probe's <c>HealthyWord</c> is still an internal const with the value <c>"Healthy"</c>, but it now reads
    /// from the classifier: the two constants are equal by construction, not by agreement.
    /// </summary>
    [Fact]
    public void TheProbeHealthyWordReadsTheClassifierWord()
    {
        var probe = ProbeHealthyWord();
        Assert.True(probe.IsLiteral, "ContainerAppProbe.HealthyWord is still a const.");
        Assert.True(probe.IsAssembly, "ContainerAppProbe.HealthyWord is still internal.");
        Assert.Equal("Healthy", probe.Value);

        var classifier = ClassifierHealthyWord();
        Assert.True(classifier.IsLiteral);
        Assert.True(classifier.IsAssembly);
        Assert.Equal("Healthy", classifier.Value);

        Assert.Equal(classifier.Value, probe.Value);
    }

    /// <summary>
    /// The badge's word for a healthy container app equals the classifier's word for a healthy state: one word,
    /// one owner, by construction.
    /// </summary>
    [Fact]
    public void TheContainerAppBadgeSaysTheClassifierHealthyWord() =>
        Assert.Equal(
            HealthClassifier.Label(HealthState.Healthy),
            ContainerAppText.Label(ContainerAppState.Healthy));

    /// <summary>
    /// The literal <c>"Healthy"</c> no longer appears in <c>ContainerAppProbe.cs</c> outside doc comments: the
    /// source says the classifier's name, not the word a second time.
    /// </summary>
    [Fact]
    public void TheProbeSourceNoLongerSpellsTheHealthyLiteral()
    {
        var path = Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "ContainerAppProbe.cs");
        Assert.True(File.Exists(path), $"Expected {path} to exist.");

        var linesSayingIt = File.ReadLines(path)
            .Where(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal))
            .Where(line => line.Contains("\"Healthy\"", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(linesSayingIt);
    }
}
