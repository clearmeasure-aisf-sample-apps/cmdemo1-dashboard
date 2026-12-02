using System.Reflection;

namespace Dashboard.Tests;

/// <summary>
/// The eight words the telemetry endpoint's <c>process</c> object is described by, pinned in one place:
/// the consts <c>ProcessVitals.ProcessWord</c>, <c>ProcessVitals.CpuPercentWord</c>,
/// <c>ProcessVitals.WorkingSetMbWord</c>, <c>ProcessVitals.GcHeapMbWord</c>,
/// <c>ProcessVitals.ThreadsWord</c>, <c>ProcessVitals.InFlightWord</c>,
/// <c>ProcessVitals.ExceptionsPerMinuteWord</c> and <c>ProcessVitals.UptimeSecondsWord</c>.
/// <see cref="ProcessVitals.Read" /> reads every value of the object through them, so a telemetry answer
/// written in those words reads back the whole process object. The consts are private, so they are
/// pinned by reflection, the way <see cref="WorkNoteWordsTests" /> and <see cref="WorkBoardWordsTests" />
/// pin the work file's words.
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
    private static readonly DateTimeOffset ReadAt = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The eight words are what the telemetry endpoint has always said them - process, cpuPercent,
    /// workingSetMb, gcHeapMb, threads, inFlight, exceptionsPerMinute, uptimeSeconds - eight different words.
    /// </summary>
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

        Assert.Equal(8, new[] { ProcessWord, CpuPercentWord, WorkingSetMbWord, GcHeapMbWord,
            ThreadsWord, InFlightWord, ExceptionsPerMinuteWord, UptimeSecondsWord }
            .Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>A telemetry <c>process</c> object written in the eight words comes back with every field of the record.</summary>
    [Fact]
    public void AProcessObjectWrittenInTheEightWordsReadsBackEveryField()
    {
        var snapshot = TelemetrySnapshot.Parse($$"""
            { "requests": { }, "process": {
                "{{CpuPercentWord}}": 3.2,
                "{{WorkingSetMbWord}}": 412,
                "{{GcHeapMbWord}}": 96,
                "{{ThreadsWord}}": 41,
                "{{InFlightWord}}": 2,
                "{{ExceptionsPerMinuteWord}}": 0,
                "{{UptimeSecondsWord}}": 5321 } }
            """, ReadAt)!;

        Assert.NotNull(snapshot.Process);
        var vitals = snapshot.Process!;
        Assert.Equal(3.2, vitals.CpuPercent);
        Assert.Equal(412, vitals.WorkingSetMb);
        Assert.Equal(96, vitals.GcHeapMb);
        Assert.Equal(41, vitals.Threads);
        Assert.Equal(2, vitals.InFlight);
        Assert.Equal(0, vitals.ExceptionsPerMinute);
        Assert.Equal(5321, vitals.UptimeSeconds);
    }

    /// <summary>The private const of that name on <see cref="ProcessVitals" />, read the way the other word tests read private words.</summary>
    private static string Word(string name) =>
        (string)typeof(ProcessVitals).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
}
