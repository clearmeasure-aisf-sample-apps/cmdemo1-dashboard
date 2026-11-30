using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// <see cref="DatabaseText" /> (a column's key words, in <c>DatabaseView.cs</c>) and <see cref="RuntimeTileShared" />
/// (the app names in a reachable title) read their comma list separator from the owner <c>CardParts.PartSeparator</c>
/// instead of keeping their own quoted literal, the way <see cref="CardPartsSeparatorOwnerTests" /> pins the Health readers.
/// </summary>
public class RuntimeListSeparatorOwnerTests
{
    private static FieldInfo PrivateConst(Type type, string name) =>
        type.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string RuntimeSource(string fileName) =>
        File.ReadAllText(Path.Combine(TestPaths.RepoRoot(), "src", "Dashboard", "Runtime", fileName));

    // ---------------------------------------------------------------- the aliases

    /// <summary>Each reader's private name is a compile-time const alias of the owner's value, not a second literal.</summary>
    [Theory]
    [InlineData(typeof(DatabaseText), "KeySeparator")]
    [InlineData(typeof(RuntimeTileShared), "NameSeparator")]
    public void TheReaderAliasesTheOwner(Type reader, string name)
    {
        var field = PrivateConst(reader, name);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral, $"{reader.Name}.{name} is a compile-time const.");
        Assert.Equal(CardParts.PartSeparator, field.GetValue(null));
    }

    // ---------------------------------------------------------------- behaviour pins

    /// <summary>A column that is both keys reads <c>primary key, foreign key</c>, joined with the owner's separator.</summary>
    [Fact]
    public void AColumnsKeyWordsJoinWithTheOwnerSeparator()
    {
        Assert.Equal("primary key" + CardParts.PartSeparator + "foreign key", DatabaseText.Key("pk,fk"));
    }

    /// <summary>Two app names in a reachable title read <c>app1, app2</c>.</summary>
    [Fact]
    public void TheAppNamesJoinWithTheOwnerSeparator()
    {
        Assert.Equal("app1, app2", RuntimeTileShared.Names(["app1", "app2"]));
    }

    // ---------------------------------------------------------------- source guard

    /// <summary>Each reader's source names the owner and holds no quoted <c>", "</c> separator literal.</summary>
    [Theory]
    [InlineData("DatabaseView.cs")]
    [InlineData("RuntimeTileShared.cs")]
    public void TheReaderNamesTheOwnerAndHoldsNoQuotedCommaLiteral(string fileName)
    {
        var source = RuntimeSource(fileName);

        Assert.Contains("CardParts.PartSeparator", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Separator = \", \";", source, StringComparison.Ordinal);
    }
}
