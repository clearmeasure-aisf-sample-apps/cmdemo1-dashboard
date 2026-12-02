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
/// <see cref="Dashboard.Runtime.RuntimeTileShared" />, read its <see cref="PartSeparator" /> for their own comma lists, and
/// <see cref="DeploymentActivity" /> (the lead before the state word of a deployment the page does not know) and
/// <see cref="VersionAssessment" /> (the lead of a version headline and of the unknown-nodes clause) read its
/// <see cref="LabelLead" /> for the one lead between a label and what it says.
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

    /// <summary>
    /// The one lead between a label and what it says, a colon and a space: <c>2.4.44: paused</c> and
    /// <c>In sync: all 3 nodes run 2.4.44</c>. Internal so <see cref="DeploymentActivity" /> (the lead before the state
    /// word of a deployment in a state the page does not know) and <see cref="VersionAssessment" /> (the lead of a version
    /// headline, and the separator before the unknown-nodes clause) read the same value instead of keeping their own copy.
    /// </summary>
    internal const string LabelLead = ": ";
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
}
