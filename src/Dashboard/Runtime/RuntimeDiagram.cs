namespace Dashboard.Runtime;

/// <summary>One environment's diagram: its manifest and the SVG as text, or the reasons there is none.</summary>
public sealed record RuntimeDiagram(string Environment, RuntimeManifest? Manifest, string? Svg, IReadOnlyList<string> Errors)
{
    public bool IsValid => PairParts.Both(Manifest, Svg);

    /// <summary>The lead of the sentence under the picture: "The diagram lacks ".</summary>
    private const string LacksLead = "The diagram lacks ";

    /// <summary>The separator between two missing box names in <see cref="Lacks"/> - a plain ", ", never an <c>and</c>.</summary>
    private const string ListSeparator = ", ";

    /// <summary>The tail that says the manifest and the SVG of the deployment do not match.</summary>
    private const string MismatchTail = ": the manifest and the SVG of this deployment do not match.";

    /// <summary>The sentence under the picture naming the boxes the manifest has and the SVG lacks; null when none is missing.</summary>
    public static string? Lacks(IReadOnlyList<string> missing) =>
        missing.Count == 0
            ? null
            : $"{LacksLead}{string.Join(ListSeparator, missing)}{MismatchTail}";
}
