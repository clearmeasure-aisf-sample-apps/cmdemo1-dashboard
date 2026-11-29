using System.Reflection;
using Dashboard.Cluster;
using Dashboard.Health;

namespace Dashboard.Tests;

/// <summary>
/// The one owner of the binary-unit factor: <c>BinaryUnits.Step</c> (1024, the bytes in a KiB, the KiB in a MiB,
/// the MiB in a GiB). <see cref="ClusterText" />'s <c>BinaryStep</c> and <see cref="VitalsText" />'s
/// <c>MegabytesPerGigabyte</c> each keep a private name for it but read the value from the owner, the way
/// <c>VitalsText.PercentSign</c> reads <see cref="Shares.PercentSign" />. The app declares
/// <c>InternalsVisibleTo</c> for <c>Dashboard.Tests</c>, so the internal const is referenced directly and the
/// private consts are pinned by reflection; the rest is pinned through the public output of the memory writers.
/// </summary>
public class BinaryUnitsOwnerTests
{
    // ---------------------------------------------------------------- the owner's value

    /// <summary>The owner holds 1024 as a compile-time const: the factor between one binary unit and the next.</summary>
    [Fact]
    public void TheOwnerHoldsTheStepConst()
    {
        var field = typeof(BinaryUnits).GetField("Step", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "BinaryUnits.Step is a compile-time const.");
        Assert.Equal(1024d, field.GetValue(null));
    }

    // ---------------------------------------------------------------- the readers

    /// <summary><see cref="ClusterText" />'s private name <c>BinaryStep</c> is a const alias of the owner's value.</summary>
    [Fact]
    public void ClusterTextBinaryStepReadsTheOwner()
    {
        var field = typeof(ClusterText).GetField("BinaryStep", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "ClusterText.BinaryStep is a compile-time const.");
        Assert.Equal(BinaryUnits.Step, field.GetValue(null));
    }

    /// <summary><see cref="VitalsText" />'s private name <c>MegabytesPerGigabyte</c> is a const alias of the owner's value.</summary>
    [Fact]
    public void VitalsTextMegabytesPerGigabyteReadsTheOwner()
    {
        var field = typeof(VitalsText).GetField("MegabytesPerGigabyte", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field!.IsLiteral, "VitalsText.MegabytesPerGigabyte is a compile-time const.");
        Assert.Equal(BinaryUnits.Step, field.GetValue(null));
    }

    // ---------------------------------------------------------------- the source guard

    /// <summary>
    /// The literal <c>= 1024</c> lives in one file only, <c>BinaryUnits.cs</c>, exactly once. The two reader files
    /// name <c>BinaryUnits.Step</c> and hold no second copy of the factor.
    /// </summary>
    [Theory]
    [InlineData("BinaryUnits.cs", "Dashboard", true)]
    [InlineData("ClusterText.cs", "Dashboard/Cluster", false)]
    [InlineData("ProcessVitals.cs", "Dashboard/Health", false)]
    public void TheFactorLiteralStaysInOneFile(string file, string folder, bool holdsTheLiteral)
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", folder, file));

        if (holdsTheLiteral)
        {
            Assert.Equal(1, source.Split("= 1024;").Length - 1);
        }
        else
        {
            Assert.DoesNotContain("= 1024;", source, StringComparison.Ordinal);
            Assert.Contains("BinaryUnits.Step", source, StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------------------- boundary checks through public output

    /// <summary>
    /// The boundary between MB and GB in <see cref="VitalsText.Memory" />: 1023 MB stays in MB, 1024 MB switches
    /// to GB and is divided by the owner's factor.
    /// </summary>
    [Theory]
    [InlineData(1023, "1023 MB")]
    [InlineData(1024, "1.0 GB")]
    public void VitalsTextMemorySwitchesAtTheOwnersStep(double megabytes, string words) =>
        Assert.Equal(words, VitalsText.Memory(megabytes));

    /// <summary>
    /// The boundary in <see cref="ClusterText.Memory" />: one GiB (1024³ bytes) is said as <c>1 GiB</c>, confirming
    /// the chain built from the owner's factor lands on the right byte count.
    /// </summary>
    [Fact]
    public void ClusterTextMemorySaysOneGiBAtTheOwnersCubed()
    {
        Assert.Equal("1 GiB", ClusterText.Memory(1073741824));
    }
}
