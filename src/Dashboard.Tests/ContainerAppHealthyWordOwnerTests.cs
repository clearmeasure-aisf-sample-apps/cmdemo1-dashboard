using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// #2854: the container-app probe's payload word is the dashboard's healthy badge word, read from
/// <see cref="HealthClassifier.HealthyWord" /> rather than spelled a second time. The probe's constant is still an
/// internal const of its own (name, accessibility and <c>IsLiteral</c> unchanged), but its value now comes from the
/// classifier, so the probe, the container-app badge and the other badges hold one word by construction.
/// <para>
/// The probe's constant is internal and the app declares no <c>InternalsVisibleTo</c>, so both words are read by
/// reflection under their own names, in the style of <c>ContainerAppHealthyWordAgreementTests</c>; the agreement is
/// pinned through the badges' public behaviour, and a source scan pins that the literal no longer sits in the probe.
/// </para>
/// </summary>
public class ContainerAppHealthyWordOwnerTests
{
    /// <summary>The internal const <paramref name="name"/> of <paramref name="owner"/>: its accessibility, literal-ness and raw value, reached by reflection.</summary>
    private static (bool IsAssembly, bool IsLiteral, string? Value) InternalConst(Type owner, string name)
    {
        var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        Assert.Null(owner.GetField(name, BindingFlags.Public | BindingFlags.Static));
        return (field!.IsAssembly, field.IsLiteral, field.GetRawConstantValue() as string);
    }

    /// <summary>The probe's <c>HealthyWord</c> reads the classifier's <c>HealthyWord</c>: the two words are equal, the
    /// classifier's value is the word it always was, and the probe's constant is still an internal literal.</summary>
    [Fact]
    public void TheProbeWordReadsTheClassifierWord()
    {
        var probe = InternalConst(typeof(ContainerAppProbe), "HealthyWord");
        Assert.True(probe.IsAssembly, "The probe's HealthyWord is internal, so the classifier's word can be read from it.");
        Assert.True(probe.IsLiteral, "The probe's HealthyWord is still a const, so IsLiteral is unchanged.");

        var classifier = InternalConst(typeof(HealthClassifier), "HealthyWord");
        Assert.True(classifier.IsAssembly, "The classifier's HealthyWord is internal, so the probe reads it.");
        Assert.True(classifier.IsLiteral, "The classifier's HealthyWord is a const.");
        Assert.Equal("Healthy", classifier.Value);

        Assert.Equal(classifier.Value!, probe.Value!);
    }

    /// <summary>The container-app badge's healthy word is the classifier's healthy badge word, read through the
    /// probe, so the badge and the classifier cannot drift.</summary>
    [Fact]
    public void TheContainerBadgeSaysTheClassifierHealthyWord()
    {
        Assert.Equal(HealthClassifier.Label(HealthState.Healthy), ContainerAppText.Label(ContainerAppState.Healthy));
    }

    /// <summary>The production code holds one "Healthy" badge/payload literal: the source scan finds it in
    /// <see cref="HealthClassifier" /> and not in <see cref="ContainerAppProbe" />, which now reads the classifier's word
    /// instead of spelling its own copy.</summary>
    [Fact]
    public void TheHealthyLiteralIsSpelledOnceInTheProbeSource()
    {
        var files = TestPaths.FilesSaying("\"Healthy\"", extensions: ["cs"]);
        Assert.Contains("HealthClassifier.cs", files);
        Assert.DoesNotContain("ContainerAppProbe.cs", files);
    }
}
