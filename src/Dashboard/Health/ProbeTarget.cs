namespace Dashboard.Health;

/// <summary>The target one probe asks (its base address, its probe path, and its optional version path): the paths are carried as <see cref="NodePath"/>, node-relative paths, so the <see cref="ProbeUrl.Combine(Uri, string)" /> join lives with the path.</summary>
public sealed record ProbeTarget(Uri BaseAddress, NodePath ProbePath, NodePath? VersionPath = null)
{
    /// <summary>The version's address, resolved the way the probe's is: <see cref="NodePath.AddressOf(Uri)"/> against the base address; null without a version path.</summary>
    public Uri? VersionAddress => VersionPath?.AddressOf(BaseAddress);

    /// <summary>The probe's read address: <see cref="NodePath.AddressOf(Uri)"/> of its probe path against its base address.</summary>
    public Uri ReadAddress => ProbePath.AddressOf(BaseAddress);
}
