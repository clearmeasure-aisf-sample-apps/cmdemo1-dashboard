namespace Dashboard.Health;

public enum SummaryLevel
{
    /// <summary>The topology has no endpoint.</summary>
    Empty,

    /// <summary>Nothing is known to be wrong, and not every endpoint has been checked.</summary>
    Pending,

    /// <summary>Every endpoint has been checked, and every one of them is healthy.</summary>
    AllHealthy,

    /// <summary>At least one endpoint is not healthy: it answered anything but HTTP 200, or gave no answer at all.</summary>
    Problems,
}

/// <summary>
/// The counts behind the header: every tile counts as one node (Front Door endpoints and web apps). <see cref="Of" />
/// is the only public way to build a <see cref="HealthSummary" />, and it refuses the counts a round of probes could
/// never produce, so <see cref="NotHealthy" /> is always in [0, Total].
/// </summary>
public sealed record HealthSummary
{
    public int Total { get; }

    public int Healthy { get; }

    public int Pending { get; }

    /// <summary>The summary before anything is counted: no node at all, so its level is <see cref="SummaryLevel.Empty" />.</summary>
    public static HealthSummary Empty { get; } = new(0, 0, 0);

    /// <summary>
    /// The only public way to build a <see cref="HealthSummary" /> from the three counts: it refuses the counts a round
    /// of probes could never produce, so <see cref="NotHealthy" /> is always in [0, Total].
    /// </summary>
    public static HealthSummary Of(int total, int healthy, int pending)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(total, nameof(total));
        ArgumentOutOfRangeException.ThrowIfNegative(healthy, nameof(healthy));
        ArgumentOutOfRangeException.ThrowIfNegative(pending, nameof(pending));

        if (healthy > total || pending > total - healthy)
        {
            throw new ArgumentOutOfRangeException(nameof(pending));
        }

        return new HealthSummary(total, healthy, pending);
    }

    private HealthSummary(int total, int healthy, int pending)
    {
        Total = total;
        Healthy = healthy;
        Pending = pending;
    }

    public void Deconstruct(out int total, out int healthy, out int pending)
    {
        total = Total;
        healthy = Healthy;
        pending = Pending;
    }

    public int NotHealthy => NotHealthyOf(Total, Healthy, Pending);

    /// <summary>
    /// The not-healthy count is whatever is neither healthy nor pending: <paramref name="total" /> minus the healthy
    /// and the pending. The constructor refuses the counts a round of probes could never produce, so NotHealthy is
    /// always in [0, Total].
    /// </summary>
    internal static int NotHealthyOf(int total, int healthy, int pending) => total - healthy - pending;

    /// <summary>
    /// The level the counts fall on, asked in order of precedence: a total of nothing outranks a problem, and a problem
    /// outranks a pending check. The first ask that holds decides the level.
    /// </summary>
    public SummaryLevel Level => this switch
    {
        _ when Total == 0 => SummaryLevel.Empty,
        _ when NotHealthy > 0 => SummaryLevel.Problems,
        _ when Pending > 0 => SummaryLevel.Pending,
        _ => SummaryLevel.AllHealthy,
    };

    public string Text => SummaryWords.Text(Level, Total, Healthy, Pending);

    public static HealthSummary Of(IEnumerable<HealthState> states)
    {
        ArgumentNullException.ThrowIfNull(states);
        var walked = states.ToList();

        return new HealthSummary(
            walked.Count,
            walked.Count(state => state == HealthState.Healthy),
            walked.Count(state => state == HealthState.Pending));
    }
}
