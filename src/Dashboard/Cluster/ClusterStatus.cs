using System.Text.Json;
using Dashboard.Health;

namespace Dashboard.Cluster;

/// <summary>What a file's content held: the facts, or why there are none (<paramref name="Problem"/>, the end of a sentence).</summary>
public sealed record Parsed<T>(T? Value, string? Problem = null)
    where T : class;

/// <summary>
/// The live status of the cluster: the content of the file at <c>cluster.statusUrl</c> of the topology
/// (<c>cluster.json</c>), which a collector inside the cluster writes every <see cref="IntervalSeconds"/>. CPU is in
/// millicores, memory and the capacity of a volume in bytes. Every part but the names is optional.
/// </summary>
/// <param name="Generated">When the collector wrote the file: the facts are as of then.</param>
/// <param name="IntervalSeconds">How often the collector writes.</param>
/// <param name="KubernetesVersion">The version of the cluster's API server.</param>
public sealed record ClusterStatus(
    DateTimeOffset? Generated,
    int? IntervalSeconds,
    string? KubernetesVersion,
    IReadOnlyList<ClusterNode> Nodes,
    IReadOnlyList<ClusterNamespace> Namespaces)
{
    /// <summary>The cluster file's top-level list word for its nodes.</summary>
    private const string NodesWord = "nodes";

    /// <summary>The cluster file's top-level list word for its namespaces.</summary>
    private const string NamespacesWord = "namespaces";

    /// <summary>A node's Ready condition and a pod's all-containers-ready flag.</summary>
    internal const string ReadyWord = "ready";

    /// <summary>A node's pod-count object and a namespace's pod list.</summary>
    internal const string PodsWord = "pods";

    /// <summary>A pod's phase and a volume claim's phase.</summary>
    internal const string PhaseWord = "phase";

    /// <summary>A node's pod capacity and a volume claim's size in bytes.</summary>
    internal const string CapacityWord = "capacity";

    /// <summary>The word the file uses for how often the collector writes it.</summary>
    private const string IntervalSecondsWord = "intervalSeconds";

    /// <summary>The word the file uses for the version of the cluster's API server.</summary>
    private const string KubernetesVersionWord = "kubernetesVersion";

    /// <summary>A file is stale when it is older than this many of the collector's intervals.</summary>
    public const int StaleIntervals = 4;

    /// <summary>A file younger than this is never stale, however often the collector writes.</summary>
    public static readonly TimeSpan MinimumStaleAfter = TimeSpan.FromSeconds(60);

    /// <summary>The age from which the file is stale: the <see cref="ClusterStaleness"/> of the collector's interval.</summary>
    public TimeSpan StaleAfter => new ClusterStaleness(IntervalSeconds).After;

    /// <summary>Every pod with its namespace, in the order of the file.</summary>
    public IEnumerable<(ClusterNamespace Namespace, ClusterPod Pod)> Pods =>
        from space in Namespaces
        from pod in space.Pods
        select (space, pod);

    /// <summary>True when the collector wrote the file longer ago than <see cref="StaleAfter"/>. A file that does not say when is not stale.</summary>
    public bool IsStale(DateTimeOffset now) => Generated is { } generated && now - generated > StaleAfter;

    /// <summary>The moment the facts are of: ages and the rules about them are counted from it. The page's clock for a file that does not say.</summary>
    public DateTimeOffset AsOf(DateTimeOffset now) => Generated ?? now;

    /// <summary>
    /// Reads the file. It must be a JSON object with <c>nodes</c> or <c>namespaces</c>; a node, a namespace, a pod or
    /// a volume without a name is left out, and unknown fields are ignored. If a field is spelled more than once, the
    /// last spelling is the one the reader takes - the fact it gives is the fact the file gives last.
    /// </summary>
    public static Parsed<ClusterStatus> Parse(string? json) =>
        JsonRead.Root(json,
            root =>
            {
                if (!JsonRead.HasArray(root, NodesWord) && !JsonRead.HasArray(root, NamespacesWord))
                {
                    return new Parsed<ClusterStatus>(null, $"the file has neither {NodesWord} nor {NamespacesWord}");
                }

                return new Parsed<ClusterStatus>(new ClusterStatus(
                    JsonRead.Generated(root),
                    JsonRead.Count(root, IntervalSecondsWord),
                    JsonRead.Text(root, KubernetesVersionWord),
                    JsonRead.Named(root, NodesWord, ClusterNode.Read),
                    JsonRead.Named(root, NamespacesWord, ClusterNamespace.Read)));
            },
            problem => new Parsed<ClusterStatus>(null, problem));
}

/// <summary>
/// The one home of the stale rule of <see cref="ClusterStatus"/>: a file written every <paramref name="IntervalSeconds"/>
/// is stale from <see cref="After"/> - <see cref="ClusterStatus.StaleIntervals"/> of the intervals, and
/// <see cref="ClusterStatus.MinimumStaleAfter"/> at least (also for an interval absent, zero or negative).
/// </summary>
/// <param name="IntervalSeconds">How often the collector writes; null when the file does not say.</param>
public readonly record struct ClusterStaleness(int? IntervalSeconds)
{
    /// <summary>The age from which the file is stale: four intervals of the collector, and a minute at least.</summary>
    public TimeSpan After
    {
        get
        {
            var intervals = TimeSpan.FromSeconds((double)ClusterStatus.StaleIntervals * (IntervalSeconds ?? 0));
            return intervals > ClusterStatus.MinimumStaleAfter ? intervals : ClusterStatus.MinimumStaleAfter;
        }
    }
}

/// <summary>One resource (CPU in millicores, or memory in bytes) of a node or a pod. Each number may be absent.</summary>
/// <param name="Usage">What is used now; null while the cluster has no measurement (no metrics yet, a finished pod).</param>
/// <param name="Requests">What the pods ask for.</param>
/// <param name="Limits">What the pods may use at most; null when none is set.</param>
/// <param name="Allocatable">A node only: what it offers to pods.</param>
public sealed record ResourceUse(double? Usage, double? Requests, double? Limits, double? Allocatable = null)
{
    public static ResourceUse None { get; } = new(null, null, null);

    /// <summary>The word a node or a pod element uses for its CPU resource object.</summary>
    internal const string CpuWord = "cpu";

    /// <summary>The word a node or a pod element uses for its memory resource object.</summary>
    internal const string MemoryWord = "memory";

    /// <summary>The word a resource object uses for what is used now.</summary>
    private const string UsageWord = "usage";

    /// <summary>The word a resource object uses for what the pods ask for.</summary>
    private const string RequestsWord = "requests";

    /// <summary>The word a resource object uses for what the pods may use at most.</summary>
    private const string LimitsWord = "limits";

    /// <summary>The word a node's resource object uses for what it offers to pods.</summary>
    private const string AllocatableWord = "allocatable";

    internal static ResourceUse Read(JsonElement? section) =>
        section is null
            ? None
            : new ResourceUse(
                Usage: JsonRead.Number(section, UsageWord),
                Requests: JsonRead.Number(section, RequestsWord),
                Limits: JsonRead.Number(section, LimitsWord),
                Allocatable: JsonRead.Number(section, AllocatableWord));

    /// <summary>The resource of <paramref name="word" /> under <paramref name="element" />; <see cref="None" /> when the element does not say it.</summary>
    internal static ResourceUse Of(JsonElement element, string word) => Read(JsonRead.Section(element, word));
}

/// <summary>One node of the cluster.</summary>
/// <param name="Ready">The node's Ready condition; false when the file does not say.</param>
/// <param name="Pressures">
/// The conditions that are true among MemoryPressure, DiskPressure, PIDPressure and NetworkUnavailable.
/// </param>
/// <param name="Unschedulable">The node is cordoned: it takes no new pod.</param>
/// <param name="Pool">The node pool it belongs to.</param>
/// <param name="Size">The size of its virtual machine.</param>
/// <param name="Zone">Its availability zone; null where the region or the pool has none.</param>
/// <param name="Pods">How many pods run on it.</param>
/// <param name="PodCapacity">How many it can take.</param>
public sealed record ClusterNode(
    string Name,
    bool Ready,
    IReadOnlyList<string> Pressures,
    bool Unschedulable,
    string? Pool,
    string? Size,
    string? Zone,
    string? KubeletVersion,
    DateTimeOffset? CreatedAt,
    ResourceUse Cpu,
    ResourceUse Memory,
    int? Pods,
    int? PodCapacity)
{
    /// <summary>Ready and under no pressure. A cordoned node is still a healthy one.</summary>
    public bool IsHealthy => Ready && Pressures.Count == 0;

    /// <summary>The word a node element uses for its true pressure conditions.</summary>
    private const string PressuresWord = "pressures";

    /// <summary>The word a node element uses for its cordoned flag.</summary>
    private const string UnschedulableWord = "unschedulable";

    /// <summary>The word a node element uses for the node pool it belongs to.</summary>
    private const string PoolWord = "pool";

    /// <summary>The word a node element uses for the size of its virtual machine.</summary>
    private const string SizeWord = "size";

    /// <summary>The word a node element uses for its availability zone.</summary>
    private const string ZoneWord = "zone";

    /// <summary>The word a node element uses for its kubelet's version.</summary>
    private const string KubeletVersionWord = "kubeletVersion";

    /// <summary>The word a node element uses for when it was created.</summary>
    private const string CreatedAtWord = "createdAt";

    /// <summary>The word a node's pod-count object uses for how many pods run on it.</summary>
    private const string CountWord = "count";

    internal static ClusterNode Read(string name, JsonElement element)
    {
        var pods = JsonRead.Section(element, ClusterStatus.PodsWord);
        return new ClusterNode(
            name,
            JsonRead.Flag(element, ClusterStatus.ReadyWord) ?? false,
            [.. JsonRead.Items(element, PressuresWord)
                .Where(pressure => pressure.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(pressure.GetString()))
                .Select(pressure => pressure.GetString()!.Trim())],
            JsonRead.Flag(element, UnschedulableWord) ?? false,
            JsonRead.Text(element, PoolWord),
            JsonRead.Text(element, SizeWord),
            JsonRead.Text(element, ZoneWord),
            JsonRead.Text(element, KubeletVersionWord),
            JsonRead.Time(element, CreatedAtWord),
            ResourceUse.Of(element, ResourceUse.CpuWord),
            ResourceUse.Of(element, ResourceUse.MemoryWord),
            JsonRead.Count(pods, CountWord),
            JsonRead.Count(pods, ClusterStatus.CapacityWord));
    }
}

/// <summary>One namespace with its pods and its volume claims.</summary>
/// <exception cref="ArgumentNullException"><paramref name="Pods"/> or <paramref name="Volumes"/> is null.</exception>
public sealed record ClusterNamespace(string Name, IReadOnlyList<ClusterPod> Pods, IReadOnlyList<ClusterVolume> Volumes)
{
    /// <summary>The pods of the namespace; never null.</summary>
    public IReadOnlyList<ClusterPod> Pods { get; init; } = Pods ?? throw new ArgumentNullException(nameof(Pods));

    /// <summary>The volume claims of the namespace; never null.</summary>
    public IReadOnlyList<ClusterVolume> Volumes { get; init; } = Volumes ?? throw new ArgumentNullException(nameof(Volumes));

    /// <summary>The word a namespace element uses for its volume claims.</summary>
    private const string VolumesWord = "volumes";

    internal static ClusterNamespace Read(string name, JsonElement element) =>
        new(
            name,
            JsonRead.Named(element, ClusterStatus.PodsWord, ClusterPod.Read),
            JsonRead.Named(element, VolumesWord, ClusterVolume.Read));
}

/// <summary>One pod.</summary>
/// <param name="Workload">The name of the workload that owns it; null for a pod of its own.</param>
/// <param name="Kind">The kind of that workload: Deployment, StatefulSet, DaemonSet, Job or Pod.</param>
/// <param name="Node">The node it runs on.</param>
/// <param name="Phase">The pod phase of Kubernetes: Pending, Running, Succeeded, Failed or Unknown (also when the file does not say).</param>
/// <param name="Ready">Every container is ready; false when the file does not say.</param>
/// <param name="Restarts">How often its containers were started again.</param>
/// <param name="Reason">
/// Why a container that is not ready waits or ended, or the pod's own reason: CrashLoopBackOff, ImagePullBackOff,
/// Evicted, Completed. Null without one.
/// </param>
/// <param name="StartedAt">When the pod started: its age is counted from it.</param>
public sealed record ClusterPod(
    string Name,
    string? Workload,
    string? Kind,
    string? Node,
    string Phase,
    bool Ready,
    int? Containers,
    int? ContainersReady,
    int Restarts,
    string? Reason,
    DateTimeOffset? StartedAt,
    ResourceUse Cpu,
    ResourceUse Memory)
{
    /// <summary>The word a pod element uses for the name of the workload that owns it.</summary>
    private const string WorkloadWord = "workload";

    /// <summary>The word a pod element uses for the kind of that workload.</summary>
    private const string KindWord = "kind";

    /// <summary>The word a pod element uses for the node it runs on.</summary>
    private const string NodeWord = "node";

    /// <summary>The word a pod element uses for how many containers it has.</summary>
    private const string ContainersWord = "containers";

    /// <summary>The word a pod element uses for how many of its containers are ready.</summary>
    private const string ContainersReadyWord = "containersReady";

    /// <summary>The word a pod element uses for how often its containers were started again.</summary>
    private const string RestartsWord = "restarts";

    /// <summary>The word a pod element uses for why a container waits or ended.</summary>
    private const string ReasonWord = "reason";

    /// <summary>The word a pod element uses for when the pod started.</summary>
    private const string StartedAtWord = "startedAt";

    public const string Pending = "Pending";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Unknown = "Unknown";

    /// <summary>What the page calls the pod: its workload, or its own name without one.</summary>
    public string Label => Workload ?? Name;

    internal static ClusterPod Read(string name, JsonElement element) =>
        new(
            Name: name,
            Workload: JsonRead.Text(element, WorkloadWord),
            Kind: JsonRead.Text(element, KindWord),
            Node: JsonRead.Text(element, NodeWord),
            Phase: JsonRead.Text(element, ClusterStatus.PhaseWord) ?? Unknown,
            Ready: JsonRead.Flag(element, ClusterStatus.ReadyWord) ?? false,
            Containers: JsonRead.Count(element, ContainersWord),
            ContainersReady: JsonRead.Count(element, ContainersReadyWord),
            Restarts: JsonRead.Count(element, RestartsWord) ?? 0,
            Reason: JsonRead.Text(element, ReasonWord),
            StartedAt: JsonRead.Time(element, StartedAtWord),
            Cpu: ResourceUse.Of(element, ResourceUse.CpuWord),
            Memory: ResourceUse.Of(element, ResourceUse.MemoryWord));
}

/// <summary>One volume claim of a namespace.</summary>
/// <param name="Capacity">Its size in bytes.</param>
/// <param name="Phase">Bound, Pending or Lost.</param>
public sealed record ClusterVolume(string Name, double? Capacity, string? Phase)
{
    internal static ClusterVolume Read(string name, JsonElement element) =>
        new(name, JsonRead.Number(element, ClusterStatus.CapacityWord), JsonRead.Text(element, ClusterStatus.PhaseWord));
}

/// <summary>The pod phases of Kubernetes the page tells apart; <see cref="Other"/> for any other word.</summary>
public enum PodPhaseKind
{
    /// <summary>A word the page does not know: neither of the five below.</summary>
    Other,

    Pending,

    Running,

    Succeeded,

    Failed,

    /// <summary>Kubernetes' own Unknown, which is also the phase of a pod whose file does not say.</summary>
    Unknown,
}

/// <summary>
/// A pod's phase as a value the page asks about instead of a string it compares: parsed once, in the exact case
/// Kubernetes writes it (<c>running</c> is a word the page does not know), and keeping the word as the file held it
/// for the label the page shows.
/// </summary>
/// <param name="Text">The word as the file held it.</param>
public readonly record struct PodPhase(string Text)
{
    /// <summary>The word as the file held it.</summary>
    public string Text { get; } = Text;

    /// <summary>Which of the phases the page knows the word is; <see cref="PodPhaseKind.Other"/> for any other.</summary>
    public PodPhaseKind Kind { get; } = Parse(Text);

    /// <summary>True for a word the page does not know, and for Kubernetes' own Unknown.</summary>
    public bool IsUnknown => Kind is PodPhaseKind.Other or PodPhaseKind.Unknown;

    /// <summary>True when the phase is <paramref name="kind"/>.</summary>
    public bool Is(PodPhaseKind kind) => Kind == kind;

    public override string ToString() => Text;

    private static PodPhaseKind Parse(string? text) => text switch
    {
        ClusterPod.Pending => PodPhaseKind.Pending,
        ClusterPod.Running => PodPhaseKind.Running,
        ClusterPod.Succeeded => PodPhaseKind.Succeeded,
        ClusterPod.Failed => PodPhaseKind.Failed,
        ClusterPod.Unknown => PodPhaseKind.Unknown,
        _ => PodPhaseKind.Other,
    };
}
