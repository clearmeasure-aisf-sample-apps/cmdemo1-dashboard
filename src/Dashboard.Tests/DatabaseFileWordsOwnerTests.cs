namespace Dashboard.Tests;

/// <summary>
/// Pins the database file words owned as consts: a live column's <c>type</c>, <c>nullable</c> and <c>key</c> in
/// <see cref="DatabaseParser"/>, and a manifest table's <c>alias</c> and <c>qualifiedName</c> in
/// <see cref="DatabaseTableReader"/>, with the refusal text built from them.
/// </summary>
public class DatabaseFileWordsOwnerTests
{
    [Fact]
    public void TheLiveColumnWordsKeepTheirFileValues()
    {
        Assert.Equal("type", DatabaseParser.ColumnTypeField);
        Assert.Equal("nullable", DatabaseParser.NullableField);
        Assert.Equal("key", DatabaseParser.KeyField);
    }

    [Fact]
    public void TheManifestTableWordsKeepTheirFileValues()
    {
        Assert.Equal("alias", DatabaseTableReader.AliasField);
        Assert.Equal("qualifiedName", DatabaseTableReader.QualifiedNameField);
    }

    [Fact]
    public void TheRequiredFieldsRefusalTextIsUnchanged()
    {
        Assert.Equal("alias, qualifiedName and name are required.", DatabaseTableReader.RequiredFields);
    }

    [Fact]
    public void ALiveColumnWrittenWithTheOwnedWordsIsRead()
    {
        const string json = $$"""
            { "tables": [ { "schema": "dbo", "name": "Employee", "columns": [
              { "{{DatabaseParser.TableNameField}}": "Id", "{{DatabaseParser.ColumnTypeField}}": "int", "{{DatabaseParser.NullableField}}": false, "{{DatabaseParser.KeyField}}": "PK" }
            ] } ] }
            """;

        var live = DatabaseParser.ParseLive(json)!;

        var column = Assert.Single(Assert.Single(live.Tables).Columns);
        Assert.Equal(new DatabaseColumn("Id", "int", false, "pk"), column);
    }

    [Fact]
    public void AManifestTableWrittenWithTheOwnedWordsIsRead()
    {
        const string json = $$"""
            { "environment": "tdd", "database": "db", "tables": [
              { "{{DatabaseTableReader.AliasField}}": "emp", "{{DatabaseTableReader.QualifiedNameField}}": "dbo.Employee", "name": "Employee", "schema": "dbo" }
            ] }
            """;

        var manifest = DatabaseParser.ParseManifest(json);

        var table = Assert.Single(manifest.Value!.Tables);
        Assert.Equal("emp", table.Alias);
        Assert.Equal("dbo.Employee", table.QualifiedName);
        Assert.Empty(manifest.Errors);
    }
}
