using Nwn.Preview.Areas;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>One instance's new uniform scale after a Ctrl+wheel gesture.</summary>
/// <param name="Instance">The instance as it was when the gesture began.</param>
/// <param name="Scale">The uniform scale to give it (1 is unscaled).</param>
public sealed record InstanceScaleChange(InstanceMarker Instance, float Scale);
