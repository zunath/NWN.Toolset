namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// What an area resize would do, computed without touching the documents so the host can warn
/// before applying. <see cref="Outcome"/> is <see cref="AreaTileEditOutcome.Changed"/> when the
/// resize can be applied.
/// </summary>
public sealed record AreaResizePreview(
    AreaTileEditOutcome Outcome,
    int NewWidth,
    int NewHeight,
    int ColumnOffset,
    int RowOffset,
    int AddedTileCount,
    int RemovedTileCount,
    IReadOnlyList<AreaResizeRemovedInstance> RemovedInstances)
{
    /// <summary>World metres the existing instances move east.</summary>
    public float ShiftX => ColumnOffset * AreaResizeEditor.TileSize;

    /// <summary>World metres the existing instances move north.</summary>
    public float ShiftY => RowOffset * AreaResizeEditor.TileSize;

    /// <summary>True when applying the resize would delete placed instances.</summary>
    public bool RemovesInstances => RemovedInstances.Count > 0;
}
