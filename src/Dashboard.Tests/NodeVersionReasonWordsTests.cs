using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// Pins <c>NodeVersion</c>'s reason words to one owner: each state's <see cref="NodeVersion.UnknownReason" /> is exactly
/// its word, and the record's private consts hold those words. The consts are private, so they are read by reflection.
/// </summary>
public class NodeVersionReasonWordsTests
{
    private static string Const(string name) =>
        (string)typeof(NodeVersion)
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!
            .GetRawConstantValue()!;

    [Theory]
    [InlineData(HealthState.Pending, "BeingCheckedReason", "is being checked")]
    [InlineData(HealthState.Unreachable, "UnreachableReason", "is unreachable")]
    [InlineData(HealthState.Healthy, "NoVersionReason", "reports no version")]
    [InlineData(HealthState.Unhealthy, "NoVersionReason", "reports no version")]
    [InlineData((HealthState)4, "NoVersionReason", "reports no version")]
    public void EachStatesReasonIsItsNamedWord(HealthState state, string constName, string word)
    {
        Assert.Equal(word, Const(constName));
        Assert.Equal(word, new NodeVersion("westus3", state, null).UnknownReason);
    }

    [Fact]
    public void TheReasonLeadIsOneSpace() =>
        Assert.Equal(" ", Const("ReasonLead"));
}
