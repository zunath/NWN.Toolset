namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>Host-localized captions for the placed-object detail form.</summary>
public sealed record AreaInstanceDetailLabels(string Tag, string X, string Y, string Z,
    string FacingX, string FacingY, string Width, string Height)
{
    /// <summary>Caption of the single heading angle, in degrees.</summary>
    public string Facing { get; init; } = "Facing (deg)";

    /// <summary>Header of the visual-transform group.</summary>
    public string Transform { get; init; } = "Transform";

    /// <summary>Caption of the scale row.</summary>
    public string Scale { get; init; } = "Scale";

    /// <summary>Caption of the toggle that edits all three scale axes as one value.</summary>
    public string ScaleLock { get; init; } = "Uniform";

    /// <summary>Caption of the rotation row, in degrees.</summary>
    public string Rotate { get; init; } = "Rotate (deg)";

    /// <summary>Caption of the translation row.</summary>
    public string Translate { get; init; } = "Translate";

    /// <summary>Caption of the button that returns the transform to the default.</summary>
    public string ResetTransform { get; init; } = "Reset";
}
