namespace Dashboard.Health;

/// <summary>
/// The three sentences every reader of a file the dashboard does not own says when what it was pointed at is no file:
/// nothing to read, text that is no JSON object, text that is no JSON at all. They are copy a viewer reads, not
/// diagnostics - <see cref="Dashboard.Cluster.Parsed{T}.Problem" /> carries them to
/// <see cref="Dashboard.Cluster.SourceReading{T}.Detail" /> and to the card under it, and
/// <see cref="PinnedVersions.Detail" /> to the version line - so they are held in the one place
/// <see cref="JsonRead" /> already owns the rest of what those readers have in common. A reader that words one of them
/// a second way is a card that says "the file is empty" for one source and something else for another, which is a
/// difference no reader can do anything with.
/// <para>
/// Each is the end of a sentence, lower case and with no full stop, the way every other refusal of the page is worded.
/// The tests that pin a refusal quote these names rather than typing the words again, so a rewording is one edit and
/// no drift; the page-facing tests that name what the card shows (<c>ClusterReaderEdgeCaseTests</c>,
/// <c>ClusterMonitorEdgeCaseTests</c>) keep the words themselves, so that a change here is a change they see.
/// </para>
/// <para>
/// The whole-sentence members (<see cref="MissingOrEmpty" />, <see cref="NotAnObjectAt" />, <see cref="NotAnArrayAt" />,
/// <see cref="MissingOrNotAnArray" />, <see cref="ServerAnswered" />,
/// <see cref="NotLoaded" />, <see cref="NoPathOfThisSite" />)
/// are the ends of a load failure or a bad entry, said by <see cref="Dashboard.Runtime.RuntimeLoader" /> and
/// <see cref="TopologyLoader" /> when a file of the dashboard's own site cannot be read, and by the readers of
/// <c>topology.json</c> and <c>runtime/</c> when an entry of a file is no object or a required word is missing:
/// the server answered a status that is not a success, the request failed, the path names no file of this site,
/// an entry is not a JSON object, an entry that should be a list is not a JSON array, or a required word is absent, null or blank. They are full sentences with a
/// full stop, unlike the three ends above, because they stand alone where the page shows them.
/// </para>
/// </summary>
internal static class FileProblems
{
    /// <summary>There was nothing to read: no content at all, or content of nothing but blanks.</summary>
    public const string Empty = "the file is empty";

    /// <summary>There was content and it is JSON, but not the one shape every such file holds: an object.</summary>
    public const string NotAnObject = "the file does not contain a JSON object";

    /// <summary>There was content and it is not JSON: cut off, mistyped, or not text at all.</summary>
    public const string Broken = "the file is not valid JSON";

    /// <summary>
    /// A required word of the file is absent, null, or blank at <paramref name="place"/> (a dotted path such as
    /// <c>environments[0].name</c>). Unlike the three ends above, this is a whole refusal of a runtime reader: the place,
    /// a colon, and the words ending with a full stop, the way those readers' refusals are worded.
    /// </summary>
    public static string MissingOrEmpty(string place) => $"{place}: missing or empty.";

    /// <summary>
    /// An entry of a file is not a JSON object, at <paramref name="place"/> (a dotted path such as
    /// <c>environments[0]</c> or <c>cluster</c>). Unlike the file-level <see cref="NotAnObject" /> const, this is a whole
    /// refusal of a runtime reader, not a sentence ending: the place, a colon, and the words ending with a full stop.
    /// </summary>
    public static string NotAnObjectAt(string place) => $"{place}: not an object.";

    /// <summary>
    /// An entry of a file that should be a list is not a JSON array, at <paramref name="place"/> (a dotted path such as
    /// <c>environments[0].nodes</c> or <c>nodes</c>). Like <see cref="NotAnObjectAt" />, this is a whole refusal of a
    /// runtime reader: the place, a colon, and the words ending with a full stop.
    /// </summary>
    public static string NotAnArrayAt(string place) => $"{place}: not an array.";

    /// <summary>
    /// A required list of a file is absent or is not a JSON array, at <paramref name="place"/> (a section such as
    /// <c>environments</c>). Like <see cref="MissingOrEmpty" />, this is a whole refusal of a runtime reader: the place,
    /// a colon, and the words ending with a full stop.
    /// </summary>
    public static string MissingOrNotAnArray(string place) => $"{place}: missing or not an array.";

    /// <summary>The server answered a status that is not a success: the status, and the file asked for.</summary>
    public static string ServerAnswered(int status, string file) => $"The server answered HTTP {status} for {file}.";

    /// <summary>A file could not be read: the subject (a path or the words <c>The file</c>), and the reason.</summary>
    public static string NotLoaded(string file, string reason) => $"{file} could not be loaded: {reason}";

    /// <summary>A path names no file of this site: the path as it was written.</summary>
    public static string NoPathOfThisSite(string path) => $"{path} is no path of this site.";
}
