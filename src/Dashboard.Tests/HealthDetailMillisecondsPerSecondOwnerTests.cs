using System.Reflection;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the milliseconds-in-a-second fact: the BCL's <see cref="TimeSpan.MillisecondsPerSecond" />
/// (a compile-time constant since .NET 7). <see cref="HealthDetailText.MillisecondsPerSecond" /> keeps its private
/// name for <see cref="HealthDetailText.Duration" /> but reads the value from the BCL, the way <c>DeliveryText.LeadTime</c>
/// reads <see cref="TimeSpan.MinutesPerHour" /> and <see cref="TimeSpan.HoursPerDay" />, and <c>DeploymentText.MinutesBeforeHours</c>
/// reads <c>(int)TimeSpan.MinutesPerHour</c>. The app declares no <c>InternalsVisibleTo</c>, so the private const is
/// pinned by reflection, and the source guard asserts no hand-rolled <c>1000</c> literal remains in the declaration.
/// </summary>
public class HealthDetailMillisecondsPerSecondOwnerTests
{
    private static FieldInfo HealthDetailField =>
        typeof(HealthDetailText).GetField("MillisecondsPerSecond", BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- the owner read

    /// <summary>
    /// The health detail's private name is a compile-time const that reads the BCL's
    /// <see cref="TimeSpan.MillisecondsPerSecond" />: the value is the BCL's, not a hand-rolled literal.
    /// </summary>
    [Fact]
    public void TheMillisecondsPerSecondReadsTheBclOwner()
    {
        Assert.True(HealthDetailField.IsLiteral, "HealthDetailText.MillisecondsPerSecond is a compile-time const.");
        Assert.Equal((double)TimeSpan.MillisecondsPerSecond, HealthDetailField.GetValue(null));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>
    /// <c>HealthDetail.cs</c> names the BCL owner and holds no hand-rolled <c>MillisecondsPerSecond = 1000</c>
    /// declaration: the fact is read from the BCL, the way <c>DeliveryText</c> and <c>DeploymentText</c> do.
    /// </summary>
    [Fact]
    public void HealthDetailNamesTheBclOwnerAndHoldsNoHandRolledLiteral()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Health", "HealthDetail.cs"));

        Assert.Contains("TimeSpan.MillisecondsPerSecond", source, StringComparison.Ordinal);
        Assert.DoesNotContain("MillisecondsPerSecond = 1000", source, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- behavior pin

    /// <summary>
    /// The boundary and the divisor still say the same thing the BCL's constant says: exactly one second is
    /// <c>1 s</c>, and one-tenth under it is still a milliseconds length - the rounding at the boundary is
    /// unchanged by reading the factor from the BCL.
    /// </summary>
    [Fact]
    public void TheBoundaryIsSaidAsASecondAndJustBelowItAsMilliseconds()
    {
        Assert.Equal("1 s", HealthDetailText.Duration(TimeSpan.MillisecondsPerSecond));
        Assert.EndsWith("ms", HealthDetailText.Duration(TimeSpan.MillisecondsPerSecond - 0.1), StringComparison.Ordinal);
    }
}
