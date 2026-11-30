namespace Dashboard.Tests;

/// <summary>
/// The shared fixtures the runtime-payload test family builds its scenarios from: the moment the page checked,
/// the page's address, the container-app and Octopus addresses the topology names, a node that does not answer, and
/// an answer of a given status. Owned here so each test class references one source.
/// </summary>
internal static class RuntimePayloadTestFixtures
{
    // ---------------------------------------------------------------- probe fixtures

    public static readonly DateTimeOffset Now = new(2026, 10, 4, 22, 0, 0, TimeSpan.Zero);
    public static readonly Uri Page = new("http://localhost:5210/");

    public static readonly ProbeResult NoAnswer = new(HealthState.Unreachable, null, null, Now, null, "No answer within 10 s.");

    public static ProbeResult Answer(int status, string version = "2.4.21") =>
        new(HealthClassifier.FromStatusCode(status), status, 40, Now, version);

    // ---------------------------------------------------------------- helper-test fixtures

    /// <summary>The moment the page checked (same instant as <see cref="Now"/>).</summary>
    public static readonly DateTimeOffset Checked = Now;

    public const string AppUrl = "https://ca-demo-uat-scorecard.graybush-1.southcentralus.azurecontainerapps.io";
    public static readonly Uri AppUri = new(AppUrl);
    public static readonly Uri Project = new("https://octopus.example.net/app#/Spaces-1/projects/demo-ui");
    public const string Release = "https://octopus.example.net/app#/Spaces-1/projects/demo-ui/deployments/releases/2.4.15";
    public const string Commit = "0a1b2c3d4e5f60718293a4b5c6d7e8f901234567";
    public const string CommitPage = "https://github.example.net/o/r/commit/0a1b2c3d4e5f60718293a4b5c6d7e8f901234567";

    /// <summary>A node of the diagram, as the manifest gives one: an address, a deployable and a health path.</summary>
    public static RuntimeNode Node(
        RuntimeNodeKind kind = RuntimeNodeKind.ContainerApp,
        string? url = AppUrl,
        string? deployable = "scorecard",
        string? healthPath = "/health") =>
        new("cax_1", kind, "ca-demo-uat-scorecard", url is null ? null : new Uri(url), deployable, HealthPath: healthPath);

    /// <summary>A deployable of the topology, with the project's page in Octopus Deploy and the build its node reports.</summary>
    public static DeployableStatus Deployable(Uri? project = null, BuildInfo? build = null)
    {
        var deployable = new DeployableStatus(new DeployableInfo("ui", null, new NodePath("/_healthcheck"), new NodePath("/alive"), new NodePath("/_version"), [], ProjectUrl: project));
        deployable.RecordBuild(build, build?.Version);
        return deployable;
    }

    public static BuildInfo Built(string version = "2.4.15", string commit = Commit, string? commitUrl = CommitPage)
    {
        var address = commitUrl is null ? string.Empty : $", \"commitUrl\": \"{commitUrl}\"";
        return BuildInfo.Parse($$"""{ "version": "{{version}}", "commit": "{{commit}}"{{address}} }""")!;
    }

    public static ContainerAppStatus Seen(
        ContainerAppState state,
        int? status = null,
        int? ms = null,
        bool opaque = false) =>
        new(
            state,
            new ContainerAppAnswer("/_healthcheck", true, status, opaque, ms, Checked, status is null && !opaque ? "No answer within 10 s." : null));
}
