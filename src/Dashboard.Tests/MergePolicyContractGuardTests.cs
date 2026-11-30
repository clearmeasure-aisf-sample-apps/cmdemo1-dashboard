namespace Dashboard.Tests;

/// <summary>
/// Guards the EXPLICIT merge-policy contract in <c>scripts/Write-BuildFacts.ps1</c>: the policy scriptblock no
/// longer receives its arguments as implicit named parameters (<c>&amp; $policy -known &lt;stored&gt; -incoming
/// &lt;value&gt;</c>). Instead the script must define a <c>MergeInput</c> class with the typed properties
/// <c>[object]$Known</c> and <c>[object]$Incoming</c>, construct a <c>[MergeInput]::new( ... )</c> at the call
/// site, and pass that single value object to the policy. <c>Merge-DictionaryValue</c> must keep existing, and
/// both the max and the first-or-true policies (<c>$mergeMax</c>, <c>$mergeFirstOrTrue</c>) must remain — the
/// contract change is about how the policy receives its input, not about removing either policy. Also
/// guards the merge-policy shape for the complexity totals: the last-wins complexity merge must go through
/// <c>Merge-DictionaryValue</c> rather than a bare index assignment into <c>$Totals.Complexity</c>.
/// </summary>
public class MergePolicyContractGuardTests
{
    /// <summary>
    /// The script defines the <c>MergeInput</c> value-object class: without it there is no explicit carrier for
    /// the policy's two inputs and the old implicit named-parameter invocation would remain the only option.
    /// </summary>
    [Fact]
    public void ScriptDefinesTheMergeInputClass()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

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
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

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
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.DoesNotContain("& $policy -known ", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// <c>Merge-DictionaryValue</c> still exists: the merge machinery is being re-contracted, not deleted.
    /// </summary>
    [Fact]
    public void MergeDictionaryValueStillExists()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Contains("function Merge-DictionaryValue", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Both policies still exist — <c>$mergeMax</c> and <c>$mergeFirstOrTrue</c>: the contract change must not
    /// drop either merge policy while re-shaping how they receive their input.
    /// </summary>
    [Fact]
    public void BothMergePoliciesStillExist()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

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
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.Contains("[MergeInput]::new(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("param($input)", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Guards the last-wins complexity merge: the complexity totals merge must call
    /// <c>Merge-DictionaryValue</c> with <c>$Totals.Complexity</c> instead of assigning straight into the
    /// dictionary with a bare index assignment, which would bypass the shared merge policy.
    /// </summary>
    [Fact]
    public void ComplexityMergeUsesMergeDictionaryValueNotBareIndexAssignment()
    {
        var text = TestPaths.ReadScriptText("Write-BuildFacts.ps1");

        Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex(@"^\s*\$Totals\.Complexity\[\["), text);
        Assert.Contains("-dictionary $Totals.Complexity", text, StringComparison.Ordinal);
    }
}
