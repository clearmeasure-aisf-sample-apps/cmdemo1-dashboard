using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The JSON shape <see cref="ContainerAppProbe.IsHealthyPayload" /> reads, as its private <c>StatusField</c> and
/// <c>ObjectStart</c> name it: a body that starts (after trimming) with <c>{</c> is read as a JSON object, and its
/// top-level <c>status</c> property, matched case-sensitively by name, says the healthy word in any case.
/// </summary>
public class ContainerAppHealthyPayloadShapeTests
{
    private static object? PrivateConst(string name)
    {
        var field = typeof(ContainerAppProbe).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(field);
        Assert.True(field.IsLiteral);
        Assert.True(field.IsPrivate, $"{name} is private to the probe.");
        return field.GetRawConstantValue();
    }

    [Fact]
    public void StatusFieldIsTheLowercaseTopLevelPropertyName()
    {
        Assert.Equal("status", PrivateConst("StatusField"));
    }

    [Fact]
    public void ObjectStartIsAnOpeningBrace()
    {
        Assert.Equal('{', PrivateConst("ObjectStart"));
    }

    [Fact]
    public void LowercaseHealthyStatusValueIsHealthy()
    {
        Assert.True(ContainerAppProbe.IsHealthyPayload(200, """{"status":"healthy"}"""));
    }

    [Fact]
    public void CapitalisedStatusPropertyIsNotHealthyBecausePropertyMatchingIsCaseSensitive()
    {
        Assert.False(ContainerAppProbe.IsHealthyPayload(200, """{"Status":"Healthy"}"""));
    }

    [Fact]
    public void ArrayBodyIsNotHealthyBecauseItDoesNotStartWithTheObjectBrace()
    {
        Assert.False(ContainerAppProbe.IsHealthyPayload(200, """["Healthy"]"""));
    }

    [Fact]
    public void JsonBodyPaddedWithWhitespaceIsHealthyBecauseItIsTrimmedFirst()
    {
        Assert.True(ContainerAppProbe.IsHealthyPayload(200, """  {"status":"Healthy"}  """));
    }
}
