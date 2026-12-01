using System.Text.Json;

namespace Dashboard.Tests;

/// <summary>
/// The shared root word for the array of environment entries and its typed reader on <see cref="JsonRead"/> (#3053):
/// the cost file and the delivery file both read it through this one owner, so a rename in the contract cannot
/// silently drift one parser from the other.
/// </summary>
public class JsonReadEnvironmentsTests
{
    private static JsonElement? Root(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    [Fact]
    public void EnvironmentsWordIsEnvironments() =>
        Assert.Equal("environments", JsonRead.EnvironmentsWord);

    [Fact]
    public void EnvironmentsReturnsTheItemsOfTheArray()
    {
        var itemNames = JsonRead.Environments(Root("""{ "environments": [ { "name": "prod" }, { "name": "uat" } ] }"""))
            .Select(item => JsonRead.Text(item, "name"))
            .ToList();

        Assert.Equal(2, itemNames.Count);
        Assert.Equal(["prod", "uat"], itemNames);
    }

    [Fact]
    public void EnvironmentsIsEmptyWhenTheArrayIsMissing() =>
        Assert.Empty(JsonRead.Environments(Root("{ }")));

    [Fact]
    public void EnvironmentsIsEmptyWhenTheValueIsNotAnArray() =>
        Assert.Empty(JsonRead.Environments(Root("""{ "environments": 7 }""")));

    [Fact]
    public void EnvironmentsIsEmptyWhenTheValueIsAnObject() =>
        Assert.Empty(JsonRead.Environments(Root("""{ "environments": { "name": "prod" } }""")));

    [Fact]
    public void EnvironmentsIsEmptyWhenTheValueIsNull() =>
        Assert.Empty(JsonRead.Environments(Root("""{ "environments": null }""")));

    [Fact]
    public void EnvironmentsIsEmptyOnANullRoot() =>
        Assert.Empty(JsonRead.Environments(null));

    [Fact]
    public void EnvironmentsAgreesWithItemsUnderEnvironmentsWord()
    {
        const string json = """{ "environments": [ { "name": "prod" } ] }""";
        var root = Root(json);

        Assert.Equal(JsonRead.Items(root, JsonRead.EnvironmentsWord), JsonRead.Environments(root));
    }

    [Fact]
    public void ACostFileThatUsesTheSharedWordStillParsesItsEnvironments()
    {
        const string json = """{ "environments": [ { "name": "prod", "yesterday": 1.5 } ] }""";
        var report = CostReport.Parse(json);

        Assert.NotNull(report);
        Assert.Single(report.Entries);
        Assert.Equal("prod", report.Entries[0].Name);
    }

    [Fact]
    public void ADeliveryFileThatUsesTheSharedWordStillParsesItsEnvironments()
    {
        const string json = """{ "environments": [ { "name": "prod", "deployables": [ { "name": "ui" } ] } ] }""";
        var report = DeliveryReport.Parse(json);

        Assert.NotNull(report);
        Assert.Single(report.Environments);
        Assert.Equal("prod", report.Environments[0].Name);
    }
}
