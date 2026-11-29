namespace Dashboard.Health;

/// <summary>The target one probe asks (its base address, its probe path, and its optional version path), built at the call site to remove the positional Uri/string arguments.</summary>
public sealed record ProbeTarget(Uri BaseAddress, string ProbePath, string? VersionPath = null)
{
    /// <summary>The version's address, resolved the way the probe's is; null without a version path.</summary>
    public Uri? VersionAddress => VersionPath is null ? null : ProbeUrl.Combine(BaseAddress, VersionPath);

    /// <summary>The probe's read address: its base address joined with its probe path.</summary>
    public Uri ReadAddress => ProbeUrl.Combine(BaseAddress, ProbePath);
}
