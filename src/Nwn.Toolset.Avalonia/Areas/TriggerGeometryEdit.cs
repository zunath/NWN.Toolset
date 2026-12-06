using System.Numerics;
using Nwn.Preview.Areas;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>
/// A finished edit of one trigger's polygon, ready to commit as a single undoable change.
/// </summary>
/// <param name="Instance">The trigger as it was when the gesture began.</param>
/// <param name="LocalPoints">
/// The whole new polygon as offsets from the trigger's position. Heights are the ground heights the
/// view shows, so hand the list to <c>AreaInstanceEditor.SetTriggerGeometry</c>, which keeps the
/// stored fields of vertices that did not move instead of writing these heights over them.
/// </param>
/// <param name="Kind">What was done.</param>
public sealed record TriggerGeometryEdit(
    InstanceMarker Instance,
    IReadOnlyList<Vector3> LocalPoints,
    TriggerGeometryEditKind Kind);
