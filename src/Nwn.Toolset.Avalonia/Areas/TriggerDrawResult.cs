using System.Numerics;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>A polygon the builder drew in the viewport to become a new trigger.</summary>
/// <param name="Blueprint">The value passed to <c>BeginTriggerDraw</c>, so the host knows which blueprint to place.</param>
/// <param name="WorldPoints">The polygon's vertices in world space, in the order they were clicked (at least three).</param>
public sealed record TriggerDrawResult(string? Blueprint, IReadOnlyList<Vector3> WorldPoints);
