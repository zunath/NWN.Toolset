using Nwn.Authoring.Areas.Tiles;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>Per-cell tile properties: the lights, animation loops, rotation, height and variant.</summary>
public sealed partial class AreaTileEditor
{
    /// <summary>The highest value a light slot accepts (the GFF field is a byte).</summary>
    public const int MaximumLightIndex = 255;

    // A tile struct missing a lighting field reads as the toolset default CreateTileStruct writes.
    private const int DefaultLight = 0;
    private const int DefaultAnimationLoop = 1;

    /// <summary>Reads every inspector value of one cell, or null when it is outside the grid or has no tile.</summary>
    public AreaTileValues? ReadTileValues(int column, int row)
    {
        var are = new AreDocument(_documents.Area.Document);
        if (AreaTiles.StateAt(are, column, row) is not { } state)
            return null;
        var tile = are.Tiles[AreaTiles.IndexOf(are, column, row)];
        return new AreaTileValues(
            state.TileId, state.Orientation, state.HeightLevel,
            tile.GetIntOrNull("Tile_MainLight1") ?? DefaultLight,
            tile.GetIntOrNull("Tile_MainLight2") ?? DefaultLight,
            tile.GetIntOrNull("Tile_SrcLight1") ?? DefaultLight,
            tile.GetIntOrNull("Tile_SrcLight2") ?? DefaultLight,
            (tile.GetIntOrNull("Tile_AnimLoop1") ?? DefaultAnimationLoop) != 0,
            (tile.GetIntOrNull("Tile_AnimLoop2") ?? DefaultAnimationLoop) != 0,
            (tile.GetIntOrNull("Tile_AnimLoop3") ?? DefaultAnimationLoop) != 0);
    }

    /// <summary>Sets main light <paramref name="slot"/> (1 or 2) to a lightcolor.2da index on the cells (default: the selection).</summary>
    public AreaTileEditOutcome SetMainLight(int slot, int colorIndex, IReadOnlyList<(int Column, int Row)>? cells = null) =>
        slot is 1 or 2 && colorIndex is >= 0 and <= MaximumLightIndex
            ? SetByteField($"Tile_MainLight{slot}", colorIndex, DefaultLight, $"Set tile main light {slot}", cells)
            : AreaTileEditOutcome.Rejected;

    /// <summary>Sets source light <paramref name="slot"/> (1 or 2) to a lightcolor.2da index on the cells (default: the selection).</summary>
    public AreaTileEditOutcome SetSourceLight(int slot, int colorIndex, IReadOnlyList<(int Column, int Row)>? cells = null) =>
        slot is 1 or 2 && colorIndex is >= 0 and <= MaximumLightIndex
            ? SetByteField($"Tile_SrcLight{slot}", colorIndex, DefaultLight, $"Set tile source light {slot}", cells)
            : AreaTileEditOutcome.Rejected;

    /// <summary>Turns animation loop <paramref name="loop"/> (1 to 3) on or off on the cells (default: the selection).</summary>
    public AreaTileEditOutcome SetAnimationLoop(int loop, bool enabled, IReadOnlyList<(int Column, int Row)>? cells = null) =>
        loop is >= 1 and <= 3
            ? SetByteField($"Tile_AnimLoop{loop}", enabled ? 1 : 0, DefaultAnimationLoop, $"Set tile animation loop {loop}", cells)
            : AreaTileEditOutcome.Rejected;

    /// <summary>
    /// Sets the orientation (0 to 3 quarter turns) of the cells without re-solving neighbours,
    /// as the Aurora toolset's tile properties do.
    /// </summary>
    public AreaTileEditOutcome SetOrientation(int orientation, IReadOnlyList<(int Column, int Row)>? cells = null)
    {
        if (orientation is < 0 or > 3)
            return AreaTileEditOutcome.Rejected;
        return ApplyToCells("Rotate tile", cells, (are, column, row) =>
            AreaTiles.SetOrientation(are, column, row, orientation));
    }

    /// <summary>
    /// Sets the raw height level of the cells (not below <see cref="AreaTiles.MinimumHeightLevel"/>)
    /// without building cliff pieces; <see cref="AdjustSelectedHeight"/> is the terrain-aware path.
    /// </summary>
    public AreaTileEditOutcome SetHeight(int heightLevel, IReadOnlyList<(int Column, int Row)>? cells = null)
    {
        if (heightLevel < AreaTiles.MinimumHeightLevel)
            return AreaTileEditOutcome.Rejected;
        return ApplyToCells("Set tile height", cells, (are, column, row) =>
            AreaTiles.SetHeightLevel(are, column, row, heightLevel));
    }

    /// <summary>The variants of the tile at a cell, for a "variant 2 of 3" display.</summary>
    public AreaTileVariantSet GetVariants(int column, int row)
    {
        var are = new AreDocument(_documents.Area.Document);
        var tileset = ResolveTileset(are);
        if (tileset == null || AreaTiles.StateAt(are, column, row) is not { } state ||
            state.TileId < 0 || state.TileId >= tileset.Tiles.Count)
            return AreaTileVariantSet.None;
        return BuildVariants(tileset, state);
    }

    /// <summary>Switches the tile at one cell to variant <paramref name="variantIndex"/> of <see cref="GetVariants"/>.</summary>
    public AreaTileEditOutcome SelectVariant(int column, int row, int variantIndex)
    {
        var variants = GetVariants(column, row);
        if (variants.Candidates.Count == 0)
            return ResolveTileset(new AreDocument(_documents.Area.Document)) == null
                ? AreaTileEditOutcome.MissingTileset
                : AreaTileEditOutcome.Rejected;
        if (variantIndex < 0 || variantIndex >= variants.Candidates.Count)
            return AreaTileEditOutcome.Rejected;
        var target = variants.Candidates[variantIndex];
        return ApplyToCells("Set tile variant", new[] { (column, row) }, (are, c, r) =>
            AreaTiles.SetTile(are, c, r, target.TileId, target.Orientation));
    }

    /// <summary>
    /// Moves every cell (default: the selection) to its next (<paramref name="delta"/> +1) or
    /// previous variant, wrapping, each within its own variant list, as one undo step.
    /// </summary>
    public AreaTileEditOutcome StepVariant(int delta, IReadOnlyList<(int Column, int Row)>? cells = null)
    {
        if (delta == 0)
            return AreaTileEditOutcome.NoChange;
        var are = new AreDocument(_documents.Area.Document);
        if (ResolveTileset(are) == null)
            return AreaTileEditOutcome.MissingTileset;
        var moves = new List<(int Column, int Row, TileCandidate Target)>();
        foreach (var (column, row) in ResolveTargets(are, cells))
        {
            var variants = GetVariants(column, row);
            if (variants.Candidates.Count < 2)
                continue;
            var count = variants.Candidates.Count;
            var index = ((variants.CurrentIndex + Math.Sign(delta)) % count + count) % count;
            moves.Add((column, row, variants.Candidates[index]));
        }
        if (moves.Count == 0)
            return AreaTileEditOutcome.NoChange;
        return FinishClipboardEdit(_documents.ExecuteArea("Step tile variant", () =>
        {
            foreach (var move in moves)
                AreaTiles.SetTile(are, move.Column, move.Row, move.Target.TileId, move.Target.Orientation);
        }));
    }

    private AreaTileEditOutcome SetByteField(
        string field,
        int value,
        int missingDefault,
        string description,
        IReadOnlyList<(int Column, int Row)>? cells) =>
        ApplyToCells(description, cells, (are, column, row) =>
        {
            var tile = are.Tiles[AreaTiles.IndexOf(are, column, row)];
            // Write only a real change: a missing field that already reads as the value stays missing.
            if ((tile.GetIntOrNull(field) ?? missingDefault) != value)
                tile.SetInt(field, GffFieldType.Byte, value);
        });

    private AreaTileEditOutcome ApplyToCells(
        string description,
        IReadOnlyList<(int Column, int Row)>? cells,
        Action<AreDocument, int, int> write)
    {
        var are = new AreDocument(_documents.Area.Document);
        var targets = ResolveTargets(are, cells);
        if (targets.Count == 0)
            return AreaTileEditOutcome.NoChange;
        return FinishClipboardEdit(_documents.ExecuteArea(description, () =>
        {
            foreach (var (column, row) in targets)
                write(are, column, row);
        }));
    }

    private List<(int Column, int Row)> ResolveTargets(AreDocument are, IReadOnlyList<(int Column, int Row)>? cells) =>
        (cells ?? _selectedCells).Distinct()
            .Where(cell => AreaTiles.StateAt(are, cell.Column, cell.Row) != null).ToList();
}
