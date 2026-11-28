namespace Dashboard.Tests;

/// <summary>
/// The named number formats and unit words <see cref="ClusterText"/> now reads its memory numbers and its
/// percentages through: the whole-number format of the MiB and KiB rows and of the percentage, the one-decimal
/// format of the GiB row, and the unit words beside them. The rounding and the negative-zero edges of the
/// percentage are pinned here against the named constants, so the rewrite cannot change a word it says.
/// </summary>
public class ClusterTextFormatTests
{
    // ----- the percent

    /// <summary>The whole percentage rounds to the even side and says the negative that rounds to no percent
    /// as the negative zero it is: the same output the rewrite must keep.</summary>
    [Theory]
    [InlineData(2.5, "2 %")]
    [InlineData(-0.4, "-0 %")]
    [InlineData(0, "0 %")]
    [InlineData(99.9, "100 %")]
    [InlineData(double.NaN, "NaN %")]
    [InlineData(double.PositiveInfinity, "Infinity %")]
    public void ThePercentIsSaidInItsWholeFormatWithThePercentSign(double percent, string words) =>
        Assert.Equal(words, ClusterText.Percent(percent));

    // ----- the memory

    /// <summary>The bytes at the ends of the named units: the half GiB in its one-decimal format, the byte
    /// below a KiB in the whole format of the KiB row, the half KiB the rounding rounds up, and the 1.6 MiB the
    /// whole format rounds to the MiB it reaches.</summary>
    [Theory]
    [InlineData(1.5 * 1024 * 1024 * 1024, "1.5 GiB")]
    [InlineData(1, "0 KiB")]
    [InlineData(512, "1 KiB")]
    [InlineData(1023, "1 KiB")]
    [InlineData(1024 * 1024 * 1.6, "2 MiB")]
    public void TheMemoryIsSaidInTheFormatOfTheUnitItStandsIn(double bytes, string words) =>
        Assert.Equal(words, ClusterText.Memory(bytes));

    // ----- the source guard

    /// <summary>The named formats and unit words the class says its numbers with stand as constants in its
    /// source, so the literals cannot come back beside the code that says them. The percent sign stands in
    /// <see cref="Shares" />, whose whole percent the class says.</summary>
    [Fact]
    public void TheNamedFormatsAndUnitsAreDeclaredInTheSource()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dashboard", "Cluster", "ClusterText.cs"));

        Assert.Contains("private const string WholeFormat", source, StringComparison.Ordinal);
        Assert.Contains("private const string GibibyteFormat", source, StringComparison.Ordinal);
        Assert.Contains("private const string GibibyteUnit", source, StringComparison.Ordinal);
        Assert.Contains("private const string MebibyteUnit", source, StringComparison.Ordinal);
        Assert.Contains("private const string KibibyteUnit", source, StringComparison.Ordinal);

        var shares = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dashboard", "Shares.cs"));
        Assert.Contains("internal const string PercentSign", shares, StringComparison.Ordinal);
        Assert.Contains("Shares.WholePercent(percent)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\" %\"", source, StringComparison.Ordinal);
    }

    // ----- the binary unit edges

    /// <summary>The bytes at the exact edge of each binary unit: the last byte still said in the smaller unit,
    /// then the first byte said in the next, so the rewrite of the unit chain cannot move an edge.</summary>
    [Theory]
    [InlineData(1024, "1 KiB")]
    [InlineData(1048575, "1024 KiB")]
    [InlineData(1048576, "1 MiB")]
    [InlineData(1073741823, "1024 MiB")]
    [InlineData(1073741824, "1 GiB")]
    public void TheMemoryIsSaidInTheUnitItReaches(double bytes, string words) =>
        Assert.Equal(words, ClusterText.Memory(bytes));

    /// <summary>The factor between one binary unit and the next is named once in <see cref="ClusterText" /> as
    /// <c>BinaryStep</c>: the literal 1024 stands only there, and the unit chain is built from it.</summary>
    [Fact]
    public void TheBinaryStepIsNamedAndTheChainIsBuiltFromIt()
    {
        var source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dashboard", "Cluster", "ClusterText.cs"));

        Assert.Contains("private const double BinaryStep", source, StringComparison.Ordinal);
        Assert.DoesNotContain("* 1024", source, StringComparison.Ordinal);
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Dashboard.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Dashboard.sln not found above the test output.");
    }
}
