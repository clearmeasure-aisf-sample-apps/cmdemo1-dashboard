
namespace Dashboard.Tests;

/// <summary>
/// Pins the database view's file words that <see cref="DatabaseParser"/> reads of a live column and
/// <see cref="DatabaseTableReader"/> requires of a manifest table, and the refusal text built from them.
/// </summary>
public class DatabaseFileWordsOwnerTests
{
    [Fact]
    public void TheLiveColumnWordsAreTypeNullableAndKey()
    {
        Assert.Equal("type", DatabaseParser.ColumnTypeField);
        Assert.Equal("nullable", DatabaseParser.NullableField);
        Assert.Equal("key", DatabaseParser.KeyField);
    }

    [Fact]
    public void TheRequiredTableWordsAreAliasAndQualifiedName()
    {
        Assert.Equal("alias", DatabaseTableReader.AliasField);
        Assert.Equal("qualifiedName", DatabaseTableReader.QualifiedNameField);
    }

    [Fact]
    public void TheRequiredFieldsRefusalIsUnchanged() =>
        Assert.Equal("alias, qualifiedName and name are required.", DatabaseTableReader.RequiredFields);

    [Fact]
    public void ALiveColumnWrittenWithTheWordsIsRead()
    {
        const string json = $$"""
            { "tables": [ { "schema": "dbo", "name": "Employee", "columns": [
              { "{{DatabaseParser.TableNameField}}": "Id", "{{DatabaseParser.ColumnTypeField}}": "int",
                "{{DatabaseParser.NullableField}}": false, "{{DatabaseParser.KeyField}}": "PK" } ] } ] }
            """;

        var live = DatabaseParser.ParseLive(json)!;

        var column = Assert.Single(Assert.Single(live.Tables).Columns);
        Assert.Equal(new DatabaseColumn("Id", "int", false, "pk"), column);
    }

    [Fact]
    public void AManifestTableWrittenWithTheWordsIsKept()
    {
        const string json = $$"""
            { "environment": "tdd", "database": "db", "tables": [
              { "{{DatabaseTableReader.AliasField}}": "emp", "{{DatabaseTableReader.QualifiedNameField}}": "dbo.Employee",
                "{{DatabaseParser.TableNameField}}": "Employee" } ] }
            """;

        var manifest = DatabaseParser.ParseManifest(json);

        Assert.Empty(manifest.Errors);
        var table = Assert.Single(manifest.Value!.Tables);
        Assert.Equal("emp", table.Alias);
        Assert.Equal("dbo.Employee", table.QualifiedName);
        Assert.Equal("Employee", table.Name);
    }
}
