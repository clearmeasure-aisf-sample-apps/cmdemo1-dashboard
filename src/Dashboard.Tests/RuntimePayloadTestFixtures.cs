namespace Dashboard.Tests;

/// <summary>
/// The probe fixtures both <see cref="RuntimePayloadBuilderTests"/> and <see cref="RuntimePayloadJsonGoldenTests"/>
/// build their scenarios from: the moment the page checked, the page's address, a node that does not answer, and an
/// answer of a given status.
/// </summary>
internal static class RuntimePayloadTestFixtures
{
    public static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    public static readonly Uri Page = new("http://localhost:5210/");

    public static readonly ProbeResult NoAnswer = new(HealthState.Unreachable, null, null, Now, null, "No answer within 10 s.");

    public static ProbeResult Answer(int status, string version = "2.4.21") =>
        new(HealthClassifier.FromStatusCode(status), status, 40, Now, version);
}
