namespace Dashboard.Tests;

/// <summary>A throwaway directory tree, created under the system temp location and deleted when disposed: the
/// <c>using</c> form of the try/finally cleanup a test used to write by hand.</summary>
internal sealed class TempDirectory : IDisposable
{
    private bool Disposed { get; set; }

    /// <summary>Creates a new temp subdirectory named after <paramref name="prefix" />.</summary>
    internal TempDirectory(string prefix)
    {
        FullName = Directory.CreateTempSubdirectory(prefix).FullName;
    }

    /// <summary>The full path of the temp directory.</summary>
    internal string FullName { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Disposed)
        {
            return;
        }

        Disposed = true;
        Directory.Delete(FullName, recursive: true);
    }
}
