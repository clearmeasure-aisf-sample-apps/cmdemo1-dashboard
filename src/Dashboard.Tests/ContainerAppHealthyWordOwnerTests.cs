using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The owner of the "Healthy" badge/payload word is <see cref="HealthClassifier.HealthyWord" /> (#2854):
/// <see cref="ContainerAppProbe.HealthyWord" /> reads it from there instead of spelling its own copy, so the
/// body word, the container-app badge and the other badges are one word by construction.
/// <para>
/// The constants are internal and the app declares no <c>InternalsVisibleTo</c>, so the words are read by
/// reflection under their own names, in the style of <c>ContainerAppHealthyWordAgreementTests</c> and
/// <c>BadgeWordOwnershipTests</c>; the agreement is pinned through the badges' public behaviour.
/// </para>
/// </summary>
public class ContainerAppHealthyWordOwnerTests
{
    /// <summary>
    /// True when <see cref="ContainerAppProbe.HealthyWord" /> still reports as an internal const with
    /// <c>GetRawConstantValue() == "Healthy"</c> after being initialised from another const.
    /// </summary>
    [Fact]
    public void TheProbeHealthyWordIsStillAnInternalLiteralWithTheHealthyValue()
    {
        var field = typeof(ContainerAppProbe).GetField("HealthyWord", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "ContainerAppProbe.HealthyWord is still a const.");
        Assert.True(field.IsAssembly, "ContainerAppProbe.HealthyWord is still internal.");
        Assert.Equal("Healthy", field.GetRawConstantValue() as string);
        Assert.Null(typeof(ContainerAppProbe).GetField("HealthyWord", BindingFlags.Public | BindingFlags.Static));
    }

    /// <summary>
    /// The owner check: the probe's <c>HealthyWord</c> and the classifier's <c>HealthyWord</c> are equal, read by
    /// reflection, so a re-spelled literal on either side is seen here.
    /// </summary>
    [Fact]
    public void TheProbeHealthyWordEqualsTheClassifierHealthyWord()
    {
        var probeField = typeof(ContainerAppProbe).GetField("HealthyWord", BindingFlags.NonPublic | BindingFlags.Static)!;
        var classifierField = typeof(HealthClassifier).GetField("HealthyWord", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.Equal(classifierField.GetRawConstantValue() as string, probeField.GetRawConstantValue() as string);
    }

    /// <summary>
    /// The agreement through the badges' public behaviour: the container-app badge's word for a healthy app is the
    /// same as the classifier's label for <see cref="HealthState.Healthy" />.
    /// </summary>
    [Fact]
    public void TheContainerAppBadgeSaysTheClassifierHealthyWord() =>
        Assert.Equal(HealthClassifier.Label(HealthState.Healthy), ContainerAppText.Label(ContainerAppState.Healthy));

    /// <summary>
    /// The source-scan: <c>src/Dashboard/Health/ContainerAppProbe.cs</c> no longer spells the literal
    /// <c>"Healthy"</c> on any non-doc-comment line; the only remaining copy is in <c>HealthClassifier.cs</c>.
    /// </summary>
    [Fact]
    public void TheProbeFileNoLongerSpellsTheHealthyLiteral()
    {
        var filesSaying = TestPaths.FilesSaying("\"Healthy\"", null, "cs");
        Assert.DoesNotContain("ContainerAppProbe.cs", filesSaying);
    }
}
