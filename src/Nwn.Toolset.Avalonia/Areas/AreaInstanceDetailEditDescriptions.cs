namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>Host-localized transaction descriptions for placed-instance detail edits.</summary>
public sealed record AreaInstanceDetailEditDescriptions(
    string Tag,
    string Position,
    string Facing,
    string Geometry)
{
    /// <summary>Description of a visual-transform (scale, rotate, translate) edit.</summary>
    public string Transform { get; init; } = "Transform instance";
}
