using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The eight words the telemetry endpoint's <c>process</c> object is read by, pinned in one place: the consts
/// <c>ProcessVitals.ProcessWord</c>, <c>CpuPercentWord</c>, <c>WorkingSetMbWord</c>, <c>GcHeapMbWord</c>,
/// <c>ThreadsWord</c>, <c>InFlightWord</c>, <c>ExceptionsPerMinuteWord</c> and <c>UptimeSecondsWord</c>.
/// <c>ProcessVitals.Read</c> reads through them, so a telemetry answer written in those words reads back every
/// vital. The consts are private and the app declares no <c>InternalsVisibleTo</c>, so they are pinned by
/// reflection, the way <see cref="WorkNoteWordsTests" /> and <see cref="WorkBoardWordsTests" /> pin their words.
/// </summary>
public class ProcessVitalsWordsTests
{
    private static readonly string ProcessWord = Word("ProcessWord");
    private static readonly string CpuPercentWord = Word("CpuPercentWord");
    private static readonly string WorkingSetMbWord = Word("WorkingSetMbWord");
    private static readonly string GcHeapMbWord = Word("GcHeapMbWord");
    private static readonly string ThreadsWord = Word("ThreadsWord");
    private static readonly string InFlightWord = Word("InFlightWord");
    private static readonly string ExceptionsPerMinuteWord = Word("ExceptionsPerMinuteWord");
    private static readonly string UptimeSecondsWord = Word("UptimeSecondsWord");

    /// <summary>The eight words are what the telemetry endpoint has always said them, and eight different words.</summary>
    [Fact]
    public void TheEightWordsAreTheTelemetryProcessNames()
    {
        Assert.Equal("process", ProcessWord);
        Assert.Equal("cpuPercent", CpuPercentWord);
        Assert.Equal("workingSetMb", WorkingSetMbWord);
        Assert.Equal("gcHeapMb", GcHeapMbWord);
        Assert.Equal("threads", ThreadsWord);
        Assert.Equal("inFlight", InFlightWord);
        Assert.Equal("exceptionsPerMinute", ExceptionsPerMinuteWord);
        Assert.Equal("uptimeSeconds", UptimeSecondsWord);

        Assert.Equal(8, new[] { ProcessWord, CpuPercentWord, WorkingSetMbWord, GcHeapMbWord, ThreadsWord, InFlightWord, ExceptionsPerMinuteWord, UptimeSecondsWord }
            .Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>A telemetry <c>process</c> object built from the eight words parses through the public path and
    /// every vital comes back.</summary>
    [Fact]
    public void AProcessObjectBuiltFromTheWordsReadsBackEveryVital()
    {
        var body = $$"""
            {
              "requests": { "perMinute": 3 },
              "{{ProcessWord}}": {
                "{{CpuPercentWord}}": 12.5,
                "{{WorkingSetMbWord}}": 256.0,
                "{{GcHeapMbWord}}": 64.0,
                "{{ThreadsWord}}": 21,
                "{{InFlightWord}}": 4,
                "{{ExceptionsPerMinuteWord}}": 2,
                "{{UptimeSecondsWord}}": 9180
              }
            }
            """;

        var snapshot = TelemetrySnapshot.Parse(body, new DateTimeOffset(2026, 10, 4, 22, 0, 0, TimeSpan.Zero))!;

        Assert.NotNull(snapshot);
        Assert.NotNull(snapshot.Process);
        Assert.Equal(12.5, snapshot.Process!.CpuPercent);
        Assert.Equal(256.0, snapshot.Process.WorkingSetMb);
        Assert.Equal(64.0, snapshot.Process.GcHeapMb);
        Assert.Equal(21, snapshot.Process.Threads);
        Assert.Equal(4, snapshot.Process.InFlight);
        Assert.Equal(2, snapshot.Process.ExceptionsPerMinute);
        Assert.Equal(9180L, snapshot.Process.UptimeSeconds);
    }

    /// <summary>The private const of that name on <see cref="ProcessVitals" />, read the way the other word tests read private words.</summary>
    private static string Word(string name) =>
        (string)typeof(ProcessVitals).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
}
