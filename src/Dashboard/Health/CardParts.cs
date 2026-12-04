namespace Dashboard.Health;

/// <summary>
/// The parts of one line of a card, collected in the order they are said: a part the build did not measure is given
/// as null and is left out, so the line says only what was measured. The parts are joined with <c>", "</c>, once,
/// here: <c>81.2 % of lines, 70.1 % of branches</c>. It serves the Code card's lines as well as the Delivery card's
/// failover line and its behind line and the Traffic panel's count line. <see cref="BuildText" />,
/// <see cref="HealthDetailText" />, <see cref="HistoryText" />, <see cref="FreezeText" /> and <see cref="NamedList" />,
/// along with <c>ClusterText</c>, <c>WorkItemsText</c> and <c>ApplicationText</c>, and <c>ResourceHealthText</c> (the age lead of a
/// resource-health box line), <see cref="DeploymentActivity" /> (the age, by and started-by leads of an activity line),
/// <c>VitalsText</c> (the of-which lead of a memory tooltip clause) and <c>ClusterText</c> (the meter-label tail of a node's CPU
/// and memory meters), and the Runtime folder's <see cref="Dashboard.Runtime.DatabaseText" /> and
/// <see cref="Dashboard.Runtime.RuntimeTileShared" />, read its <see cref="PartSeparator" /> for their own comma lists.
/// </summary>
public sealed class CardParts
{
    /// <summary>
    /// The one separator between the parts of a card line: a comma and a space, <c>81.2 % of lines, 70.1 % of branches</c>.
    /// Internal so <see cref="BuildText" /> (the Code card's language bar in words and its hover text),
    /// <see cref="HealthDetailText" /> (the list of entries that are not healthy), <see cref="HistoryText" />
    /// (the counted states of a history and a check's facts), <see cref="FreezeText" /> (the names a freeze covers)
    /// and <see cref="NamedList" /> (the names a headline says), and the list separators of <c>ClusterText</c>
    /// (the node pressures, the platform summary, the volume line and the pool states), <c>WorkItemsText</c>
    /// (the carried numbers and the pull requests) and <c>ApplicationText</c> (the assembly references and packages),
    /// <see cref="ResourceHealthText" /> (the age lead of a resource-health box line),
    /// <see cref="DeploymentActivity" /> (the age, by and started-by leads of an activity line),
    /// <c>VitalsText</c> (the of-which lead of a memory tooltip clause) and <c>ClusterText</c> (the meter-label tail of a node's CPU
    /// and memory meters), and
    /// <see cref="Dashboard.Runtime.DatabaseText" /> (a column's key words) and
    /// <see cref="Dashboard.Runtime.RuntimeTileShared" /> (the app names in a reachable title), read the same value instead of keeping their own copy.
    /// </summary>
    internal const string PartSeparator = ", ";
    private const string AsideLead = " ";

    private readonly List<string> phrases = [];

    /// <summary>How many parts the line says.</summary>
    public int Count => phrases.Count;

    /// <summary>Adds a part to the line; a null part (nothing measured) is left out.</summary>
    public CardParts Add(string? phrase)
    {
        if (phrase is not null)
        {
            phrases.Add(phrase);
        }

        return this;
    }

    /// <summary>The parts joined with <c>", "</c>; empty when there are none.</summary>
    public string Join() => string.Join(PartSeparator, phrases);

    /// <summary>
    /// The parts joined, then an aside after a space - <c>average 1.9, worst 34 (5,210 methods)</c>. Without parts the
    /// line is the aside alone; without an aside it is the parts alone.
    /// </summary>
    public string Join(string? aside) => aside is null ? Join() : Count == 0 ? aside : $"{Join()}{AsideLead}{aside}";

    /// <summary>
    /// Words, then a space and a tail when there is one: <c>Serilog 4.0.1</c>, <c>tdd 2.4.86</c>, <c>#181 merged</c>; the
    /// words alone without a tail. The per-label sibling of <see cref="Join(string?)" />, read by <c>ApplicationText</c>
    /// (a package and its version) and <c>WorkItemsText</c> (a place and its version, a pull and its state, a name and its number).
    /// </summary>
    internal static string WithTail(string words, string? tail) => tail is null ? words : $"{words}{AsideLead}{tail}";
}
