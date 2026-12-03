using System.Text.Json;
using Dashboard.Health;

namespace Dashboard.Runtime;

/// <summary>
/// <c>&lt;architecture&gt;/&lt;version&gt;.json</c>: the assemblies of one released version of a deployable, as its
/// repository published them next to the diagram <c>&lt;version&gt;.svg</c>. It is not the dashboard's own file, so
/// every part of it is optional and every word of it is untrusted text.
/// </summary>
/// <param name="Kind">What the artifact is, in the repository's words (<c>container image</c>); null when the file does not say.</param>
/// <param name="Process">How the artifact starts (<c>dotnet Ui.Server.dll</c>); null when not known.</param>
/// <param name="Entry">The entry assembly; null for an artifact that is not .NET.</param>
/// <param name="Truncated">The application has more assemblies than the file lists.</param>
public sealed record ApplicationArchitecture(
    string? Kind,
    string? Process,
    string? Entry,
    IReadOnlyList<ApplicationAssembly> Assemblies,
    bool Truncated);

/// <param name="Entry">The assembly the process starts with.</param>
/// <param name="References">The assemblies of the application it references.</param>
public sealed record ApplicationAssembly(string Name, bool Entry, IReadOnlyList<string> References, IReadOnlyList<ApplicationPackage> Packages);

/// <param name="Version">The package's version; null when the file does not say.</param>
public sealed record ApplicationPackage(string Name, string? Version);

/// <summary>The runtime view asks for the application view of a deployable, or for its diagram again.</summary>
/// <param name="Deployable">The deployable whose view is to be shown; null for the diagram.</param>
/// <param name="Step">The change is a step of the browser's history: its Back undoes it.</param>
public sealed record RuntimeApplicationChange(string Environment, string? Deployable, bool Step);

/// <summary>The version the application view shows of a deployable.</summary>
/// <param name="Text">The version, without build metadata.</param>
/// <param name="Runs">A node reported it; false for the version the environment pins.</param>
public sealed record ApplicationVersion(string Text, bool Runs);

/// <summary>The role of a deployable's node and the version it last reported (null when it reported none).</summary>
public sealed record NodeReport(string? Role, string? Version)
{
    /// <summary>True when the node reported a version that is more than whitespace.</summary>
    public bool Reported => !string.IsNullOrWhiteSpace(Version);
    /// <summary>True when the role is the primary's, by NodeRole.IsPrimary (role compared untrimmed).</summary>
    public bool IsPrimary => NodeRole.IsPrimary(Role);
}

public enum ApplicationReadState
{
    /// <summary>The file answered and is a JSON object.</summary>
    Read,

    /// <summary>HTTP 404: the repository published no diagram of that version.</summary>
    Missing,

    /// <summary>Anything else: no answer, refused, another status, no JSON object.</summary>
    Failed,
}

/// <summary>
/// The outcome of asking for <c>&lt;version&gt;.json</c>: the three states it says, and, for the one that failed, the
/// reasons why - said in the word and the way of <see cref="RuntimeIndexResult.Failed"/> and
/// <see cref="RuntimeParseResult{T}.Failed"/>. A read or a missing file carries no problems.
/// </summary>
/// <param name="State">What the ask answered.</param>
/// <param name="Architecture">The assemblies, when the state is <see cref="ApplicationReadState.Read" />; else null.</param>
/// <param name="Problems">Why the file could not be read, in the order they were found; empty but for <see cref="ApplicationReadState.Failed" />.</param>
public sealed record ApplicationRead(ApplicationReadState State, ApplicationArchitecture? Architecture, IReadOnlyList<string> Problems)
{
    /// <summary>HTTP 404: the named outcome that is no problem - the repository published none of that version.</summary>
    public static ApplicationRead Missing { get; } = new(ApplicationReadState.Missing, null, []);

    /// <summary>
    /// The file is no JSON object or could not be read: failed, with the reasons why. One reason or many, given one by
    /// one, or a list gathered beforehand and handed over as it is (the same list, not a copy).
    /// </summary>
    /// <param name="problems">Why the file could not be read, in the order they were found.</param>
    public static ApplicationRead Failed(params string[] problems) => new(ApplicationReadState.Failed, null, problems);

    /// <summary>The file was read: the architecture, with no problems.</summary>
    public static ApplicationRead Read(ApplicationArchitecture architecture) => new(ApplicationReadState.Read, architecture, []);
}

/// <summary>
/// Reads <c>&lt;version&gt;.json</c>. Somebody else wrote it: a part that is absent or of another type is left out,
/// and a file that is no JSON object is no file. Unknown fields are ignored.
/// </summary>
public static class ApplicationParser
{
    /// <summary>The most assemblies, references and packages of one assembly that are kept, and the longest text.</summary>
    private const int MostAssemblies = 2000;
    private const int MostEntries = 1000;
    private const int LongestText = 300;
    private const string NameField = "name";
    private const string EntryField = "entry";
    private const string AssembliesField = "assemblies";
    private const string PackagesField = "packages";
    private const string ReferencesField = "references";
    private const string KindField = "kind";
    private const string ProcessField = "process";
    private const string VersionField = "version";

    public static ApplicationArchitecture? Parse(string? json)
    {
        if (!RuntimeManifestParser.TryOpen(json, out var document, out _))
        {
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            var entry = Text(root, EntryField);
            var assemblies = JsonRead.Items(root, AssembliesField)
                .Take(MostAssemblies)
                .Select(element => Assembly(element, entry))
                .OfType<ApplicationAssembly>()
                .ToList();

            return new ApplicationArchitecture(Text(root, KindField), Text(root, ProcessField), entry, assemblies, JsonRead.Truncated(root));
        }
    }

    private static string? Text(JsonElement parent, string name) =>
        JsonRead.Text(parent, name) is { } text ? Shorten(text) : null;

    private static string Shorten(string text) => Clip.At(text, LongestText);

    private static ApplicationPackage? Package(JsonElement package) =>
        Text(package, NameField) is { } name ? new ApplicationPackage(name, Text(package, VersionField)) : null;

    private static ApplicationAssembly? Assembly(JsonElement element, string? entry) =>
        Text(element, NameField) is { } name
            ? new ApplicationAssembly(
                name,
                JsonRead.Flag(element, EntryField) ?? string.Equals(name, entry, StringComparison.Ordinal),
                Strings(element, ReferencesField),
                JsonRead.Items(element, PackagesField)
                    .Take(MostEntries)
                    .Select(Package)
                    .OfType<ApplicationPackage>()
                    .ToList())
            : null;

    private static List<string> Strings(JsonElement parent, string name) =>
    [
        .. JsonRead.Items(parent, name)
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString()?.Trim())
            .Where(text => !string.IsNullOrEmpty(text))
            .Select(text => Shorten(text!))
            .Take(MostEntries),
    ];
}

/// <summary>The words of the application view, and what it decides: which boxes lead into it, which version, which files.</summary>
public static class ApplicationText
{
    private const int LongestName = 64;
    private const int LongestVersion = 40;
    private const string NameMarks = "-_";
    private const string VersionMarks = "._+-";

    /// <summary>The word the view says of how the artifact starts, in <see cref="KindLine" /> and in the alternative text.</summary>
    private const string ProcessWord = "process";

    /// <summary>The word the view says of the entry assembly, in the alternative text.</summary>
    private const string EntryWord = "entry";

    /// <summary>The lead of the version line: <c>Version </c>, as <see cref="VersionLine" /> says it.</summary>
    private const string VersionLead = "Version ";

    /// <summary>The tail of the version line for a version a node runs: <c>as it runs</c>.</summary>
    private const string AsItRunsWords = "as it runs";

    /// <summary>The tail of the version line for a version the environment pins: <c>as pinned</c>.</summary>
    private const string AsPinnedWords = "as pinned";

    /// <summary>A deployable's name as the address takes it: letters, digits, <c>-</c> and <c>_</c>.</summary>
    public static bool IsName(string? deployable) => IsWord(deployable, LongestName, NameMarks);

    /// <summary>
    /// A version that may name a file: one to forty of letters, digits and <c>. _ + -</c>. The page asks for no file
    /// of any other version.
    /// </summary>
    public static bool IsVersion(string? version) => IsWord(version, LongestVersion, VersionMarks);

    /// <summary>A word of one to <paramref name="longest" /> characters, each an ASCII letter or digit or one of <paramref name="marks" />.</summary>
    private static bool IsWord(string? text, int longest, string marks) =>
        text is { Length: > 0 } && text.Length <= longest
        && text.All(character => char.IsAsciiLetterOrDigit(character) || marks.Contains(character, StringComparison.Ordinal));

    /// <summary>
    /// The nodes of the runtime diagram that open an application view: a web app or a container app whose manifest
    /// entry names where its deployable's diagrams are published.
    /// </summary>
    public static IReadOnlyList<RuntimeNode> Boxes(RuntimeManifest manifest) => [.. BoxesWhere(manifest, static _ => true)];

    /// <summary>The boxes of one deployable, the primary first; none for a deployable without a diagram, and for a name the address refuses.</summary>
    public static IReadOnlyList<RuntimeNode> Boxes(RuntimeManifest manifest, string? deployable) =>
        IsName(deployable)
            ? [.. BoxesWhere(manifest, node => string.Equals(node.Deployable, deployable, StringComparison.OrdinalIgnoreCase)).OrderBy(node => NodeRole.IsPrimary(node.Role) ? 0 : 1)]
            : [];

    /// <summary>
    /// The one walk over the diagram both views of the boxes take: a node is a box when it has an architecture and a
    /// name the address takes, and is kept when it also belongs to what the caller asked for - in the diagram's order.
    /// </summary>
    private static IEnumerable<RuntimeNode> BoxesWhere(RuntimeManifest manifest, Func<RuntimeNode, bool> belongs)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        return manifest.Nodes.Where(node => IsBox(node) && belongs(node));
    }

    private static bool IsBox(RuntimeNode node) => node.Architecture is not null && IsName(node.Deployable);

    /// <summary>The accessible name of an application's box in the runtime diagram.</summary>
    public static string BoxLabel(RuntimeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return $"Application {node.Deployable}: open its assemblies";
    }

    /// <summary>
    /// The version the view shows: the one a node runs (the primary's when the nodes run several, else the first one
    /// known), else the one the environment pins; null when neither is known.
    /// </summary>
    /// <param name="nodes">The deployable's nodes in their order: the role and the version each last reported.</param>
    public static ApplicationVersion? Version(IEnumerable<NodeReport> nodes, string? pinned)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var running = nodes.Where(node => node.Reported).ToList();
        if (running.Count > 0)
        {
            var chosen = running.FirstOrDefault(node => node.IsPrimary, running[0]);
            return new ApplicationVersion(chosen.Version!.Trim(), Runs: true);
        }

        return string.IsNullOrWhiteSpace(pinned) ? null : new ApplicationVersion(pinned.Trim(), Runs: false);
    }

    /// <summary>
    /// The version of a deployable in an environment the page checks: what the nodes the diagram draws report (a node
    /// is found by its address, as its tile is), and the pin of the deployable's own file or of <c>versions.json</c>.
    /// The deployable is the one the first box names; a first box that names none is refused as an argument of
    /// <paramref name="boxes" />, since no pin can be asked for it.
    /// </summary>
    /// <param name="boxes">The deployable's boxes, as <see cref="Boxes(RuntimeManifest, string?)"/> returns them.</param>
    public static ApplicationVersion? Version(IReadOnlyList<RuntimeNode> boxes, EnvironmentStatus? environment)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        if (environment is null || boxes.Count == 0)
        {
            return null;
        }

        var nodes = boxes.Select(box => new NodeReport(box.Role, CheckedNode(environment, box.Url)?.Version));
        return Version(nodes, PinOf(environment, DeployableOf(boxes)));
    }

    /// <summary>The deployable the first of the boxes names; a box without one is refused by the argument's name.</summary>
    private static string DeployableOf(IReadOnlyList<RuntimeNode> boxes) =>
        boxes[0].Deployable
        ?? throw new ArgumentException("The first box names no deployable: the boxes are the ones Boxes returns, each of a name the address takes.", nameof(boxes));

    /// <summary>
    /// The pin of a deployable in an environment: from its own file when the topology names one, else from
    /// <c>versions.json</c> - asked by the spelling the topology gives the deployable, or by <paramref name="name" />
    /// when the topology does not know it.
    /// </summary>
    private static string? PinOf(EnvironmentStatus environment, string name)
    {
        var status = environment.Deployables.FirstOrDefault(deployable => string.Equals(deployable.Info.Name, name, StringComparison.OrdinalIgnoreCase));
        return status?.Pinned is { } own ? own.Of(status.Info.Name) : environment.Pinned.Of(status?.Info.Name ?? name);
    }

    /// <summary>The line under the heading: <c>Version 1.0.42, as it runs</c>.</summary>
    public static string VersionLine(string deployable, ApplicationVersion? version) => version switch
    {
        null => $"The version of {deployable} is not known yet.",
        { Runs: true } => $"{VersionLead}{version.Text}{CardParts.PartSeparator}{AsItRunsWords}",
        _ => $"{VersionLead}{version.Text}{CardParts.PartSeparator}{AsPinnedWords}",
    };

    /// <summary>The line's tooltip: where the version is from.</summary>
    public static string VersionTitle(string deployable, string environment, ApplicationVersion? version) => version switch
    {
        null => $"{NoNodeReported(deployable, environment)}, and the environment pins none: no diagram is asked for.",
        { Runs: true } => $"The version a node of {deployable} in {environment} reported; the primary's when the nodes run several.",
        _ => $"{NoNodeReported(deployable, environment)}: this is the one the environment pins in Git.",
    };

    /// <summary>The lead of the version line's tooltip when no node spoke: <c>No node of ui in uat reported a version</c>.</summary>
    private static string NoNodeReported(string deployable, string environment) =>
        $"No node of {deployable} in {environment} reported a version";

    /// <summary>
    /// A file of one version, <c>&lt;base&gt;/&lt;version&gt;.json</c> or <c>.svg</c>; null for a version that may
    /// name no file.
    /// </summary>
    public static Uri? File(Uri architecture, string? version, string extension)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        return IsVersion(version)
            ? architecture.AppendPath($"{Uri.EscapeDataString(version!)}.{extension}")
            : null;
    }

    /// <summary>The diagram's text for a reader who does not see it: <c>Assemblies of ui 1.0.42: 3 assemblies, entry Ui.Server</c>.</summary>
    public static string AltText(string deployable, string version, ApplicationArchitecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        var count = architecture.Assemblies.Count;
        if (count == 0)
        {
            return WithTail(EmptyLead(deployable, version), ProcessWord, architecture.Process);
        }

        return WithTail(CountedLead(deployable, version, Plural.Of(count, "assembly", "assemblies")), EntryWord, architecture.Entry);
    }

    /// <summary>The lead of the no-assemblies alternative text: <c>Architecture of ui 1.0.42: no assemblies</c>.</summary>
    private static string EmptyLead(string deployable, string version) =>
        $"Architecture of {deployable} {version}: no assemblies";

    /// <summary>The lead of the counted alternative text: <c>Assemblies of ui 1.0.42: 3 assemblies</c>.</summary>
    private static string CountedLead(string deployable, string version, string counted) =>
        $"Assemblies of {deployable} {version}: {counted}";

    /// <summary>
    /// The optional tail of the alternative text: the value as it stands after its word - <c>, process dotnet
    /// Ui.Server.dll</c> - and nothing for the nothing: the empty word is still a word the file named, so the only
    /// value refused a tail is the null alone, never a word of whitespace.
    /// </summary>
    private static string WithTail(string lead, string word, string? value) =>
        value is null ? lead : $"{lead}, {word} {value}";

    /// <summary>The clause the kind line says of how the artifact starts: <c>process: dotnet Ui.Server.dll</c>.</summary>
    private static string ProcessClause(string process) => $"{ProcessWord}: {process}";

    /// <summary>What the artifact is and how it starts: <c>container image, process: dotnet Ui.Server.dll</c>; null when the file says neither.</summary>
    public static string? KindLine(ApplicationArchitecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        return (architecture.Kind, architecture.Process) switch
        {
            ({ } kind, { } process) => $"{kind}, {ProcessClause(process)}",
            ({ } kind, null) => kind,
            (null, { } process) => ProcessClause(process),
            _ => null,
        };
    }

    /// <summary>The line of a file that lists only a part of the assemblies; null for one that lists all.</summary>
    public static string? TruncatedLine(ApplicationArchitecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        return architecture.Truncated ? "The diagram and the list show only a part of the assemblies." : null;
    }

    /// <summary>The line of a version whose file did not answer, saying what it could not read; null for one that was read.</summary>
    public static string? ProblemLine(string deployable, string version, ApplicationRead read) => read switch
    {
        { State: ApplicationReadState.Failed, Problems.Count: > 0 } =>
            $"{NotReadLead(deployable, version)}: {string.Join(ProblemSeparator, read.Problems)}",
        { } => ProblemLine(deployable, version, read.State),
        _ => null,
    };

    /// <summary>The line of a version whose file did not answer, by its state alone; null for one that was read.</summary>
    public static string? ProblemLine(string deployable, string version, ApplicationReadState state) => state switch
    {
        ApplicationReadState.Missing => NotYetLine(deployable, version),
        ApplicationReadState.Failed => $"{NotReadLead(deployable, version)}.",
        _ => null,
    };

    /// <summary>The lead of the Failed line: <c>The architecture diagram of ui 1.0.42 could not be read</c>.</summary>
    private static string NotReadLead(string deployable, string version) =>
        $"The architecture diagram of {deployable} {version} could not be read";

    /// <summary>The Missing line: <c>No architecture diagram of ui 1.0.42 yet: its repository publishes one with each release.</c></summary>
    private static string NotYetLine(string deployable, string version) =>
        $"No architecture diagram of {deployable} {version} yet: its repository publishes one with each release.";

    /// <summary>The line of a version the page asks no file for.</summary>
    public static string RefusedLine(string deployable) => $"The version of {deployable} names no file: no diagram is asked for.";

    /// <summary>
    /// The links of the view's heading row: where the names of the deployable's boxes led before the boxes zoomed.
    /// Per box its own address (<c>links.site</c>, else <c>url</c>) and, where it has one, its page in the Azure
    /// portal (<c>links.portal</c> of its node in the topology, else of the manifest). One box: <see cref="LinkText.OpenTheApp"/> and
    /// <see cref="LinkText.OpenInPortal"/>; several: each link names its box by <see cref="LinkText.Open(string)"/>.
    /// </summary>
    /// <param name="boxes">The deployable's boxes, as <see cref="Boxes(RuntimeManifest, string?)"/> orders them.</param>
    /// <param name="environment">The monitor's environment of the diagram; null when the topology has none.</param>
    public static IReadOnlyList<ViewLink> Links(IReadOnlyList<RuntimeNode> boxes, EnvironmentStatus? environment)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var alone = boxes.Count == 1;
        var links = new List<ViewLink>();
        foreach (var box in boxes)
        {
            if (SiteOf(box, alone) is { } site)
            {
                links.Add(site);
            }

            if (PortalOf(box, CheckedNode(environment, box.Url), alone) is { } portal)
            {
                links.Add(portal);
            }
        }

        return links;
    }

    /// <summary>
    /// The link to where a box's app is: <c>links.site</c>, else the node's <c>url</c> - and only when that one is
    /// https. Named <see cref="LinkText.OpenTheApp"/> when the box is <paramref name="alone" /> in its row, else by
    /// <see cref="LinkText.Open(string)"/>.
    /// </summary>
    private static ViewLink? SiteOf(RuntimeNode box, bool alone) =>
        (box.Links?[RuntimeBoxLink.Site] ?? box.Url) is { } site && site.Scheme == Uri.UriSchemeHttps
            ? ViewLink.To(
                site,
                alone ? LinkText.OpenTheApp : LinkText.Open(box.Name),
                RuntimeBoxLink.SiteTitle(box.Name, site))
            : null;

    /// <summary>
    /// The link to a box's page in the Azure portal: <c>links.portal</c> of its <paramref name="node" /> in the
    /// topology, else of the box. Named <see cref="LinkText.OpenInPortal"/> when the box is <paramref name="alone" /> in its
    /// row, else after the box.
    /// </summary>
    private static ViewLink? PortalOf(RuntimeNode box, TargetStatus? node, bool alone)
    {
        if ((node?.Links[LinkSet.Portal] ?? box.Links?[LinkSet.Portal]) is not { } portal)
        {
            return null;
        }

        var named = LinkText.InPortal(box.Name);
        return ViewLink.To(portal, alone ? LinkText.OpenInPortal : named, LinkText.Portal(named));
    }

    /// <summary>
    /// The node of the environment a box stands for, found by its address as its tile is - the first such node, in
    /// the order of the topology; null for a box with no address, without an environment, or when no node has it.
    /// The addresses are compared with <see cref="Uri" /> equality, which ignores the fragment: a box at
    /// <c>https://x/a#one</c> stands for a node at <c>https://x/a#two</c>.
    /// </summary>
    private static TargetStatus? CheckedNode(EnvironmentStatus? environment, Uri? address) =>
        environment is null || address is null
            ? null
            : environment.Deployables.SelectMany(deployable => deployable.Nodes).FirstOrDefault(node => node.Url == address);

    /// <summary>"Open the diagram at full size": the image's own address, for a diagram the view fitted to its frame.</summary>
    public static ViewLink DiagramLink(Uri image, string deployable, string version)
    {
        ArgumentNullException.ThrowIfNull(image);
        return ViewLink.To(
            image,
            "Open the diagram at full size",
            $"The diagram of {deployable} {version} as its repository published it{RuntimeBoxLink.NewTabSuffix}",
            noReferrer: true);
    }

    /// <summary>A package as the list names it: <c>Serilog 4.0.1</c>.</summary>
    public static string Package(ApplicationPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);
        return package.Version is { } version ? $"{package.Name} {version}" : package.Name;
    }

    /// <summary>
    /// The separator between the references and the packages of an assembly's list: <c>Core, DataAccess</c> and
    /// <c>Serilog 4.0.1, MediatR</c>. The value is the one <see cref="CardParts.PartSeparator" /> holds; the name
    /// is kept so a runtime line reads as a list.
    /// </summary>
    private const string ListSeparator = CardParts.PartSeparator;

    /// <summary>
    /// The separator between the problems of a file that could not be read, read from
    /// <see cref="TooltipClauses.ClauseSeparator"/> so it cannot drift from the tooltip's clause separator.
    /// </summary>
    private const string ProblemSeparator = TooltipClauses.ClauseSeparator;

    /// <summary>The references of an assembly as the list names them: <c>Core, DataAccess</c>; empty when there are none.</summary>
    public static string References(ApplicationAssembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return string.Join(ListSeparator, assembly.References);
    }

    /// <summary>The packages of an assembly as the list names them: <c>Serilog 4.0.1, MediatR</c>; empty when there are none.</summary>
    public static string Packages(ApplicationAssembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return string.Join(ListSeparator, assembly.Packages.Select(Package));
    }
}

/// <summary>
/// When the file of a version is asked for: once per version while the view is open. The files of a version never
/// change, so a check round of the page asks nothing; a view opened again starts anew.
/// </summary>
public static class ApplicationRefresh
{
    /// <param name="asked">The version last asked for; null when none was.</param>
    /// <param name="version">The version the view shows now; null when none is known.</param>
    public static bool IsDue(string? asked, string? version) =>
        ApplicationText.IsVersion(version) && !string.Equals(asked, version, StringComparison.Ordinal);
}
