using System.Numerics;

namespace Nwn.Authoring.Areas.Placement;

/// <summary>
/// A drawn trigger polygon split the way a trigger stores it: the instance position and the
/// polygon as offsets from it.
/// </summary>
/// <param name="Position">Where the trigger instance sits (X, Y, Z).</param>
/// <param name="LocalPoints">The polygon as offsets from <paramref name="Position"/>.</param>
public sealed record TriggerPolygonPlacement(Vector3 Position, IReadOnlyList<Vector3> LocalPoints);
