namespace Dashboard.Health;

/// <summary>
/// How the page asks a container app (<see cref="NodeProber.ProbeContainerAppAsync" />): reading the answer first, or
/// without reading it once the app has refused this page's origin (CORS). <see cref="ContainerAppProbe.AskMode" />
/// selects it from what the page last saw.
/// </summary>
public enum ContainerAppAskMode
{
    /// <summary>Ask reading the answer first, and ask again without reading when the browser could not read it.</summary>
    Readable,

    /// <summary>Ask without reading at once, one request per probe: the app already refused this page's origin.</summary>
    Opaque,
}
