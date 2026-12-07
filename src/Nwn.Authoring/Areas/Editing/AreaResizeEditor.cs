using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Areas.Tiles;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;
using Nwn.Formats.Tilesets;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// Resizes an area: rewrites the ARE tile grid and size, shifts every GIT instance by the anchor
/// offset and deletes (with their GIC comments) the ones that would fall outside, all as one undo
/// step on the area history (the GIT and GIC edits ride in the same transaction).
/// </summary>
/// <remarks>
/// The host should call <see cref="Preview"/> first and warn when
/// <see cref="AreaResizePreview.RemovesInstances"/>. Trigger and encounter <c>Geometry</c> points
/// are relative to the instance position and stay untouched; encounter <c>SpawnPointList</c>
/// points are absolute and shift with the area. When the host passes the module entry editor and
/// the module starts in this area, the start location moves with the map in the same undo step,
/// and is pulled onto the nearest edge tile if the shrink cut its spot away. Instances the user is
/// inspecting may be removed, so the host should refresh or clear its instance selection after
/// <see cref="AreaResized"/>.
/// </remarks>
public sealed class AreaResizeEditor
{
    /// <summary>Smallest width or height, the same as area creation.</summary>
    public const int MinimumSize = 1;

    /// <summary>Largest width or height, the same as area creation.</summary>
    public const int MaximumSize = 32;

    /// <summary>World metres per tile edge.</summary>
    public const float TileSize = 10f;

    private const string EncounterList = "Encounter List";

    private static readonly (string List, ModuleResourceType? Type)[] InstanceLists =
    [
        ("Creature List", ModuleResourceType.Utc),
        ("Door List", ModuleResourceType.Utd),
        ("List", ModuleResourceType.Uti),
        ("Placeable List", ModuleResourceType.Utp),
        ("SoundList", ModuleResourceType.Uts),
        ("StoreList", ModuleResourceType.Utm),
        ("TriggerList", ModuleResourceType.Utt),
        ("WaypointList", ModuleResourceType.Utw),
        (EncounterList, null)
    ];

    private readonly AreaDocumentEditSession _documents;
    private readonly Func<string, TilesetDefinition?> _resolveTileset;
    private readonly AreaTileEditor? _tileEditor;
    private readonly ModuleEntryEditor? _moduleEntry;

    /// <summary>Raised after a resize was applied.</summary>
    public event Action? AreaResized;

    /// <param name="documents">The area's edit session.</param>
    /// <param name="resolveTileset">Resolves a tileset by resref; used to pick the fill tile for new cells.</param>
    /// <param name="tileEditor">Optional: told to clear its selection and refresh the scene after a resize.</param>
    /// <param name="moduleEntry">Optional: the module's entry point, moved with the map when it is in this area.</param>
    public AreaResizeEditor(
        AreaDocumentEditSession documents,
        Func<string, TilesetDefinition?> resolveTileset,
        AreaTileEditor? tileEditor = null,
        ModuleEntryEditor? moduleEntry = null)
    {
        _documents = documents ?? throw new ArgumentNullException(nameof(documents));
        _resolveTileset = resolveTileset ?? throw new ArgumentNullException(nameof(resolveTileset));
        _tileEditor = tileEditor;
        _moduleEntry = moduleEntry;
    }

    /// <summary>The tile offsets (columns east, rows north) existing content moves by.</summary>
    public static (int Columns, int Rows) OffsetFor(
        int oldWidth, int oldHeight, int newWidth, int newHeight, AreaResizeAnchor anchor)
    {
        var (horizontal, vertical) = anchor switch
        {
            AreaResizeAnchor.SouthWest => (-1, -1),
            AreaResizeAnchor.South => (0, -1),
            AreaResizeAnchor.SouthEast => (1, -1),
            AreaResizeAnchor.West => (-1, 0),
            AreaResizeAnchor.East => (1, 0),
            AreaResizeAnchor.NorthWest => (-1, 1),
            AreaResizeAnchor.North => (0, 1),
            AreaResizeAnchor.NorthEast => (1, 1),
            _ => (0, 0)
        };
        return (AxisOffset(newWidth - oldWidth, horizontal), AxisOffset(newHeight - oldHeight, vertical));
    }

    // -1 pins the low side (nothing shifts), +1 pins the high side (all of the change shifts),
    // 0 splits it, truncating so the extra tile of an odd change sits on the high side.
    private static int AxisOffset(int delta, int pin) => pin switch
    {
        < 0 => 0,
        > 0 => delta,
        _ => delta / 2
    };

    /// <summary>Computes what resizing to the given size would do, without changing anything.</summary>
    public AreaResizePreview Preview(int newWidth, int newHeight, AreaResizeAnchor anchor)
    {
        var are = new AreDocument(_documents.Area.Document);
        var oldWidth = AreaTiles.Width(are);
        var oldHeight = AreaTiles.Height(are);
        if (newWidth is < MinimumSize or > MaximumSize || newHeight is < MinimumSize or > MaximumSize ||
            oldWidth <= 0 || oldHeight <= 0)
            return Invalid(AreaTileEditOutcome.Rejected, newWidth, newHeight);
        if (newWidth == oldWidth && newHeight == oldHeight)
            return Invalid(AreaTileEditOutcome.NoChange, newWidth, newHeight);

        var (columns, rows) = OffsetFor(oldWidth, oldHeight, newWidth, newHeight, anchor);
        var kept = 0;
        for (var row = 0; row < oldHeight; row++)
        for (var column = 0; column < oldWidth; column++)
            if (column + columns >= 0 && column + columns < newWidth && row + rows >= 0 && row + rows < newHeight)
                kept++;

        var removed = new List<AreaResizeRemovedInstance>();
        var git = _documents.Instances.Document.Root;
        foreach (var (listName, type) in InstanceLists)
        {
            var elements = git.GetListOrEmpty(listName);
            for (var index = 0; index < elements.Count; index++)
            {
                var (x, y) = ReadPosition(type, elements[index]);
                x += columns * TileSize;
                y += rows * TileSize;
                if (x < 0 || y < 0 || x >= newWidth * TileSize || y >= newHeight * TileSize)
                    removed.Add(new AreaResizeRemovedInstance(
                        listName, type, index, InstanceFieldMap.GetTag(elements[index]), x, y));
            }
        }

        return new AreaResizePreview(
            AreaTileEditOutcome.Changed, newWidth, newHeight, columns, rows,
            newWidth * newHeight - kept, oldWidth * oldHeight - kept, removed);
    }

    /// <summary>
    /// Resizes the area. New cells use <paramref name="fill"/>, or the tileset's default solid
    /// tile (the one erase uses) when null; growing without either returns
    /// <see cref="AreaTileEditOutcome.MissingTileset"/>.
    /// </summary>
    public AreaTileEditOutcome Apply(
        int newWidth, int newHeight, AreaResizeAnchor anchor, TileCandidate? fill = null)
    {
        var preview = Preview(newWidth, newHeight, anchor);
        if (preview.Outcome != AreaTileEditOutcome.Changed)
            return preview.Outcome;

        var are = new AreDocument(_documents.Area.Document);
        var fillTile = fill;
        if (fillTile == null && preview.AddedTileCount > 0)
        {
            var tileset = string.IsNullOrWhiteSpace(are.Tileset) ? null : _resolveTileset(are.Tileset);
            if (tileset == null || TilePainter.DefaultFillTerrain(tileset) is not { } terrain)
                return AreaTileEditOutcome.MissingTileset;
            fillTile = TilePainter.FindSolidTile(tileset, terrain);
            if (fillTile == null)
                return AreaTileEditOutcome.MissingTileset;
        }

        var oldWidth = AreaTiles.Width(are);
        var oldHeight = AreaTiles.Height(are);
        var oldTiles = are.Tiles.ToArray();
        var entry = ShiftedEntry(are, preview);
        DocumentSession[] related = entry == null
            ? [_documents.Instances, _documents.Comments]
            : [_documents.Instances, _documents.Comments, _moduleEntry!.Session];
        var changed = _documents.ExecuteAreaRelated("Resize area", () =>
        {
            RewriteTiles(are, oldTiles, oldWidth, oldHeight, preview, fillTile);
            ShiftInstances(preview);
            if (entry is { } moved)
                _moduleEntry!.Document.SetEntryPosition(moved.X, moved.Y, _moduleEntry.Document.EntryZ);
        }, related);
        if (!changed)
            return AreaTileEditOutcome.NoChange;

        if (entry != null)
            _moduleEntry!.NotifyChanged();
        _tileEditor?.NotifyAreaResized();
        AreaResized?.Invoke();
        return AreaTileEditOutcome.Changed;
    }

    /// <summary>
    /// Where the module entry goes when the module starts in this area: shifted with the map, and
    /// pulled onto the nearest edge tile when that spot is no longer inside. Null when it stays.
    /// </summary>
    private (float X, float Y)? ShiftedEntry(AreDocument are, AreaResizePreview preview)
    {
        if (_moduleEntry?.Document is not { } module || !IsThisArea(module.EntryArea, are))
            return null;

        var x = Inside(module.EntryX + preview.ShiftX, preview.NewWidth);
        var y = Inside(module.EntryY + preview.ShiftY, preview.NewHeight);
        return x == module.EntryX && y == module.EntryY ? null : (x, y);

        static float Inside(float value, int tiles) =>
            value < 0f ? TileSize / 2f
            : value >= tiles * TileSize ? tiles * TileSize - TileSize / 2f
            : value;
    }

    private bool IsThisArea(string? entryArea, AreDocument are)
    {
        if (string.IsNullOrWhiteSpace(entryArea))
            return false;

        // The ARE's own ResRef, else the file name (bank.are or bank.are.json is area "bank").
        var resRef = are.Fields.GetStringOrNull("ResRef");
        if (string.IsNullOrWhiteSpace(resRef))
        {
            var name = Path.GetFileName(_documents.Area.FilePath);
            var dot = name.IndexOf('.');
            resRef = dot < 0 ? name : name[..dot];
        }

        return string.Equals(entryArea, resRef, StringComparison.OrdinalIgnoreCase);
    }

    private static void RewriteTiles(
        AreDocument are,
        JsonGffStruct[] oldTiles,
        int oldWidth,
        int oldHeight,
        AreaResizePreview preview,
        TileCandidate? fill)
    {
        var list = are.Fields.Get("Tile_List");
        for (var index = list.Elements!.Count - 1; index >= 0; index--)
            list.RemoveElementAt(index);

        // Tiles that survive are re-inserted as the same structs, so every field they carry
        // (including ones this package never reads) is untouched.
        for (var row = 0; row < preview.NewHeight; row++)
        for (var column = 0; column < preview.NewWidth; column++)
        {
            var oldColumn = column - preview.ColumnOffset;
            var oldRow = row - preview.RowOffset;
            var inside = oldColumn >= 0 && oldColumn < oldWidth && oldRow >= 0 && oldRow < oldHeight;
            var tile = inside
                ? oldTiles[oldRow * oldWidth + oldColumn]
                : AreaTemplateFactory.CreateTileStruct(fill!.Value.TileId, fill.Value.Orientation);
            list.InsertElement(row * preview.NewWidth + column, tile);
        }

        are.Width = preview.NewWidth;
        are.Height = preview.NewHeight;
    }

    private void ShiftInstances(AreaResizePreview preview)
    {
        var git = _documents.Instances.Document.Root;
        var gic = _documents.Comments.Document.Root;
        var shiftX = preview.ShiftX;
        var shiftY = preview.ShiftY;
        var removedKeys = preview.RemovedInstances.Select(item => (item.ListName, item.Index)).ToHashSet();

        foreach (var (listName, type) in InstanceLists)
        {
            if (!git.TryGet(listName, out var list) || list.Elements == null)
                continue;

            for (var index = list.Elements.Count - 1; index >= 0; index--)
            {
                if (removedKeys.Contains((listName, index)))
                {
                    list.RemoveElementAt(index);
                    if (gic.TryGet(listName, out var comments) && comments.Elements != null &&
                        index < comments.Elements.Count)
                        comments.RemoveElementAt(index);
                    continue;
                }

                ShiftInstance(type, list.Elements[index], shiftX, shiftY);
            }
        }
    }

    private static void ShiftInstance(ModuleResourceType? type, JsonGffStruct instance, float shiftX, float shiftY)
    {
        if (shiftX == 0f && shiftY == 0f)
            return;
        var (xField, yField) = PositionFields(type);
        if (instance.GetSingleOrNull(xField) is { } x)
            instance.SetSingle(xField, x + shiftX);
        if (instance.GetSingleOrNull(yField) is { } y)
            instance.SetSingle(yField, y + shiftY);

        if (type != null)
            return;
        // Encounter spawn points are stored in area coordinates.
        foreach (var spawn in instance.GetListOrEmpty("SpawnPointList"))
        {
            if (spawn.GetSingleOrNull("X") is { } sx)
                spawn.SetSingle("X", sx + shiftX);
            if (spawn.GetSingleOrNull("Y") is { } sy)
                spawn.SetSingle("Y", sy + shiftY);
        }
    }

    private static (float X, float Y) ReadPosition(ModuleResourceType? type, JsonGffStruct instance)
    {
        var (xField, yField) = PositionFields(type);
        return (instance.GetSingleOrNull(xField) ?? 0f, instance.GetSingleOrNull(yField) ?? 0f);
    }

    private static (string X, string Y) PositionFields(ModuleResourceType? type) =>
        type is ModuleResourceType.Utd or ModuleResourceType.Utp ? ("X", "Y") : ("XPosition", "YPosition");

    private static AreaResizePreview Invalid(AreaTileEditOutcome outcome, int width, int height) =>
        new(outcome, width, height, 0, 0, 0, 0, Array.Empty<AreaResizeRemovedInstance>());
}
