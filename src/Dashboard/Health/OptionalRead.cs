namespace Dashboard.Health;

/// <summary>
/// The two status rules a courtesy read of an optional JSON answer (<see cref="NodeProber"/>) can follow, as the
/// factories of its specification (<see cref="OptionalRead{T}"/>): <see cref="StatusGated{T}"/> (only a 2xx answer is
/// read; telemetry, build and the reports) and <see cref="AnyStatus{T}"/> (any answer the browser read; the health
/// detail, whose failing check answers 503 with the same JSON).
/// </summary>
internal static class OptionalRead
{
    /// <summary>The status-gated rule: only a 2xx answer is read; any other status means there is nothing to read.</summary>
    public static OptionalRead<T> StatusGated<T>(Func<string?, DateTimeOffset, T?> parse) =>
        new(status => status is >= 200 and < 300, parse);

    /// <summary>The status-agnostic rule: every answer the browser read is parsed, whatever its status.</summary>
    public static OptionalRead<T> AnyStatus<T>(Func<string?, DateTimeOffset, T?> parse) =>
        new(_ => true, parse);
}

/// <summary>
/// The specification of one courtesy read of an optional JSON answer: which HTTP statuses are worth reading
/// (<see cref="Reads"/>) and how a read body becomes the result (<see cref="Parse"/>). Made by the two rules of
/// <see cref="OptionalRead"/>. <see cref="NodeProber"/> keeps one spec per endpoint it reads, each behind its own named
/// read method (the one-per-endpoint rule documented on its specs).
/// </summary>
/// <remarks>
/// <typeparamref name="T"/> is unconstrained: the spec only carries a status rule and a parse delegate, so it can carry
/// any result, a plain string (the node's version) as well as a report record, with no wrapper type.
/// </remarks>
internal sealed class OptionalRead<T>
{
    private readonly Func<int, bool> readsStatus;

    internal OptionalRead(Func<int, bool> statusRule, Func<string?, DateTimeOffset, T?> parse)
    {
        readsStatus = statusRule;
        Parse = parse;
    }

    /// <summary>Turns a read body, and the moment it was read, into the result (or null when it is not the expected JSON).</summary>
    public Func<string?, DateTimeOffset, T?> Parse { get; }

    /// <summary>Whether an answer with <paramref name="status"/> is read at all.</summary>
    public bool Reads(int status) => readsStatus(status);

    /// <summary>
    /// The one outcome-to-value fold the courtesy reads share: <see langword="null"/> on a failed answer, otherwise parse
    /// the body when the spec's status rule (<see cref="Reads"/>) accepts the answer's status.
    /// </summary>
    public T? From(ProbeTransport.Outcome outcome, DateTimeOffset readAt) =>
        outcome.Failure is null && outcome.Status is { } status && Reads(status)
            ? Parse(outcome.Body, readAt)
            : default;
}
