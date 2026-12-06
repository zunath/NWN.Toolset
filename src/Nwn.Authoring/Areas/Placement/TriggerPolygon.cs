using System.Numerics;

namespace Nwn.Authoring.Areas.Placement;

/// <summary>Converts between world-space trigger polygons and a trigger's position-relative geometry.</summary>
public static class TriggerPolygon
{
    /// <summary>
    /// How far a trigger's points sit above its position. A new trigger's default square lays its
    /// points at this height (see <see cref="InstanceFieldMap"/>), so a drawn one matches it.
    /// </summary>
    public const float PointHeight = 0.025f;

    /// <summary>
    /// Places a trigger over a polygon drawn in world space. The position is the average of the
    /// points, which is where the default 2 m square also keeps its trigger (centred on it), and
    /// the points become offsets from it with the same small lift the default uses.
    /// </summary>
    /// <exception cref="ArgumentException">Fewer than three points, or a non-finite coordinate.</exception>
    public static TriggerPolygonPlacement FromWorldPolygon(IReadOnlyList<Vector3> worldPoints)
    {
        ArgumentNullException.ThrowIfNull(worldPoints);
        if (worldPoints.Count < 3)
            throw new ArgumentException("A trigger polygon needs at least three points.", nameof(worldPoints));
        if (worldPoints.Any(point => !float.IsFinite(point.X) || !float.IsFinite(point.Y) || !float.IsFinite(point.Z)))
            throw new ArgumentException("Trigger points must be finite.", nameof(worldPoints));

        var sum = Vector3.Zero;
        foreach (var point in worldPoints)
            sum += point;
        var position = sum / worldPoints.Count;

        var local = worldPoints
            .Select(point => new Vector3(point.X - position.X, point.Y - position.Y, point.Z - position.Z + PointHeight))
            .ToArray();
        return new TriggerPolygonPlacement(position, local);
    }
}
