using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The JSON shape <see cref="ContainerAppProbe.IsHealthyPayload" /> reads, as its private <c>StatusField</c> and
/// <c>ObjectStart</c> name it: a body that, once trimmed, starts with <c>{</c> is read as a JSON object, and its
/// top-level <c>status</c> property (matched case-sensitively, as JSON is) is compared with the healthy word in
/// any case.
/// </summary>
public class ContainerAppHealthyPayloadShapeTests
{
    private const int Ok = 200;

    private static object? PrivateConst(string name)
    {
        var field = typeof(ContainerAppProbe).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral);
        Assert.True(field.IsPrivate, $"{name} is private to the probe.");
        return field.GetRawConstantValue();
    }

    [Fact]
    public void TheStatusFieldIsThePrivateTopLevelStatusProperty() =>
        Assert.Equal("status", PrivateConst("StatusField"));

    [Fact]
    public void TheObjectStartIsThePrivateOpeningBrace() =>
        Assert.Equal('{', PrivateConst("ObjectStart"));

    [Fact]
    public void ALowercaseHealthyStatusValueIsHealthy() =>
        Assert.True(ContainerAppProbe.IsHealthyPayload(Ok, """{"status":"healthy"}"""));

    [Fact]
    public void ACapitalisedStatusPropertyIsNotHealthyBecauseJsonPropertiesAreCaseSensitive() =>
        Assert.False(ContainerAppProbe.IsHealthyPayload(Ok, """{"Status":"Healthy"}"""));

    [Fact]
    public void AnArrayBodyIsNotHealthyBecauseItDoesNotStartWithTheObjectStart() =>
        Assert.False(ContainerAppProbe.IsHealthyPayload(Ok, """["Healthy"]"""));

    [Fact]
    public void AnObjectBodyWithSurroundingWhitespaceIsHealthyBecauseTheBodyIsTrimmedFirst() =>
        Assert.True(ContainerAppProbe.IsHealthyPayload(Ok, """  {"status":"Healthy"}  """));
}
