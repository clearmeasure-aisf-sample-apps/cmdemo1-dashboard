using System.Text.RegularExpressions;

namespace Dashboard.Tests;

/// <summary>
/// Guards the EXPLICIT merge-policy contract in <c>scripts/Write-BuildFacts.ps1</c>: the policy scriptblock no
/// longer receives its arguments as implicit named parameters (<c>&amp; $policy -known &lt;stored&gt; -incoming
/// &lt;value&gt;</c>). Instead the script must define a <c>MergeInput</c> class with the typed properties
/// <c>[object]$Known</c> and <c>[object]$Incoming</c>, construct a <c>[MergeInput]::new( ... )</c> at the call
/// site, and pass that single value object to the policy. <c>Merge-DictionaryValue</c> must keep existing, and
/// both the max and the first-or-true policies (<c>$mergeMax</c>, <c>$mergeFirstOrTrue</c>) must remain — the
/// contract change is about how the policy receives its input, not about removing either policy.
/// </summary>
public partial class MergePolicyContractGuardTests
{
    /// <summary>
    /// The full text of <c>scripts/Write-BuildFacts.ps1</c>, read once through the shared helper.
    /// </summary>
    private static string BuildFactsScriptText => TestPaths.ScriptText("Write-BuildFacts.ps1");

    /// <summary>
    /// The script defines the <c>MergeInput</c> value-object class: without it there is no explicit carrier for
    /// the policy's two inputs and the old implicit named-parameter invocation would remain the only option.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheMergeInputClass()
    {
        var text = BuildFactsScriptText;

        Assert.Contains("class MergeInput", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>MergeInput</c> declares its two properties explicitly as <c>[object]$Known</c> and
    /// <c>[object]$Incoming</c>: the stored value and the incoming value are both arbitrary objects, and the
    /// policy must be able to read them by these named members rather than by implicit parameter binding.
    /// </summary>
    [Fact]
    public void MergeInputDeclaresObjectKnownAndObjectIncoming()
    {
        var text = BuildFactsScriptText;

        Assert.Contains("[object]$Known", text, StringComparison.Ordinal);
        Assert.Contains("[object]$Incoming", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The old implicit named-parameter invocation <c>&amp; $policy -known </c> is gone: a leftover call of that
    /// shape would bind the policy by parameter name instead of passing the explicit <c>MergeInput</c> value
    /// object the new contract requires.
    /// </summary>
    [Fact]
    public void TheImplicitNamedParameterPolicyInvocationIsGone()
    {
        var text = BuildFactsScriptText;

        Assert.DoesNotContain("& $policy -known ", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Merge-DictionaryValue</c> still exists: the merge machinery is being re-contracted, not deleted.
    /// </summary>
    [Fact]
    public void MergeDictionaryValueStillExists()
    {
        var text = BuildFactsScriptText;

        Assert.Contains("function Merge-DictionaryValue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Both policies still exist — <c>$mergeMax</c> and <c>$mergeFirstOrTrue</c>: the contract change must not
    /// drop either merge policy while re-shaping how they receive their input.
    /// </summary>
    [Fact]
    public void BothMergePoliciesStillExist()
    {
        var text = BuildFactsScriptText;

        Assert.Contains("$mergeMax", text, StringComparison.Ordinal);
        Assert.Contains("$mergeFirstOrTrue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The policy invocation now passes a <c>MergeInput</c>: the call site constructs
    /// <c>[MergeInput]::new( ... )</c>, and no policy declares the automatic variable as a parameter
    /// (<c>param($input)</c>): the policy reads the input's named members, it does not re-declare them.
    /// </summary>
    [Fact]
    public void ThePolicyInvocationPassesAMergeInputAndNoPolicyDeclaresTheInputParameter()
    {
        var text = BuildFactsScriptText;

        Assert.Contains("[MergeInput]::new(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("param($input)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The methods loop in <c>Merge-CoberturaClass</c> no longer assigns the <c>Complexity</c> dictionary by
    /// direct index (the last-wins pattern); it must go through <c>Merge-DictionaryValue</c> with the per-key max
    /// policy, so a method present in more than one Cobertura report keeps the maximum complexity.
    /// </summary>
    [Fact]
    public void MethodsLoopDoesNotAssignComplexityByDirectIndex()
    {
        var text = BuildFactsScriptText;

        Assert.DoesNotMatch(ComplexityIndexAssignment(), text);
    }

    /// <summary>
    /// Guard against the last-wins complexity merge: the loop in <c>Merge-CoberturaClass</c> must not write
    /// <c>$Totals.Complexity</c> via a bare index assignment; it must call <c>Merge-DictionaryValue</c> with
    /// <c>-dictionary $Totals.Complexity</c> so repeated method keys fold by per-key max instead of last-wins.
    /// </summary>
    [Fact]
    public void ComplexityMergeUsesMergeDictionaryValueNotBareIndexAssignment()
    {
        var text = BuildFactsScriptText;

        Assert.DoesNotMatch(TotalsComplexityIndex(), text);
        Assert.Contains("-dictionary $Totals.Complexity", text, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"Complexity\s*\[[^\]]*\]\s*=", RegexOptions.Singleline)]
    private static partial Regex ComplexityIndexAssignment();

    [GeneratedRegex(@"^\s*\$Totals\.Complexity\[\[")]
    private static partial Regex TotalsComplexityIndex();
}
