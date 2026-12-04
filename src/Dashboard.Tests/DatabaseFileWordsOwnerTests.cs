namespace Dashboard.Tests;

/// <summary>
/// Pins the database view's column and table file words owned by <see cref="DatabaseParser"/> and
/// <see cref="DatabaseTableReader"/>, and the refusal text built from them.
/// </summary>
public class DatabaseFileWordsOwnerTests
{
    [Fact]
    public void TheColumnFileWordsKeepTheirValues()
    {
        Assert.Equal("type", DatabaseParser.ColumnTypeField);
        Assert.Equal("nullable", DatabaseParser.NullableField);
        Assert.Equal("key", DatabaseParser.KeyField);
    }

    [Fact]
    public void TheTableFileWordsKeepTheirValues()
    {
        Assert.Equal("alias", DatabaseTableReader.AliasField);
        Assert.Equal("qualifiedName", DatabaseTableReader.QualifiedNameField);
    }

    [Fact]
    public void RequiredFieldsIsUnchanged() =>
        Assert.Equal("alias, qualifiedName and name are required.", DatabaseTableReader.RequiredFields);

    [Fact]
    public void ALiveColumnWrittenWithTheFileWordsIsRead()
    {
        const string json = $$"""
            { "tables": [ { "schema": "dbo", "name": "Employee", "columns": [
              { "{{DatabaseParser.TableNameField}}": "Id", "{{DatabaseParser.ColumnTypeField}}": "int", "{{DatabaseParser.NullableField}}": false, "{{DatabaseParser.KeyField}}": "PK" } ] } ] }
            """;

        var live = DatabaseParser.ParseLive(json)!;

        Assert.Equal(new DatabaseColumn("Id", "int", false, "pk"), Assert.Single(Assert.Single(live.Tables).Columns));
    }

    [Fact]
    public void ATableWrittenWithTheFileWordsIsRead()
    {
        const string json = $$"""
            { "{{DatabaseTableReader.AliasField}}": "e", "{{DatabaseTableReader.QualifiedNameField}}": "dbo.Employee", "{{DatabaseParser.TableNameField}}": "Employee" }
            """;
        using var document = System.Text.Json.JsonDocument.Parse(json);

        var (table, error) = DatabaseTableReader.Read(document.RootElement, 0);

        Assert.Null(error);
        Assert.Equal("e", table!.Alias);
        Assert.Equal("dbo.Employee", table.QualifiedName);
    }
}
