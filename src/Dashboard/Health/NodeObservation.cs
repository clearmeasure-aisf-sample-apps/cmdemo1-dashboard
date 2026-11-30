namespace Dashboard.Health;

/// <summary>What the page knew about one endpoint at one check: the input of <see cref="EventDetector"/>.</summary>
/// <param name="Checks">The entries of the node's detailed health check; null when the check read none.</param>
public sealed record NodeObservation(HealthState State, string? Version, TelemetrySnapshot? Telemetry, ProbeResult? Last = null, HealthDetail? Checks = null)
{
    public static NodeObservation Of(TargetStatus target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return new NodeObservation(target.State, target.Version, target.Telemetry, target.Last, target.HealthDetail);
    }

    /// <summary>
    /// The observation of a target as it stands before the round's recording of it: with the entries of the detailed
    /// health check it last read, the input of the comparison that follows the recording.
    /// </summary>
    internal static NodeObservation BeforeRecording(TargetStatus target) => Of(target) with { Checks = target.LastReadHealthDetail };

    /// <summary>
    /// A check without telemetry (the app was down) is compared with the last reading that had some; so are
    /// the entries of the detailed health check (a check that read none, or the probe Liveness, hides no change).
    /// </summary>
    internal static NodeObservation WithLastTelemetry(NodeObservation before, TargetStatus target) =>
        before with { Telemetry = before.Telemetry ?? target.Samples.Reverse().Skip(1).FirstOrDefault(sample => sample is not null) };
}
