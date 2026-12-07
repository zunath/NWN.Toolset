using System.Globalization;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Areas.Tiles;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;
using Nwn.Formats.Tilesets;

namespace Nwn.Authoring.Tests.Areas.Editing;

[TestClass]
public sealed class AreaTilePropertyAndResizeTests
{
    private static readonly TilesetDefinition Tileset = new()
    {
        Floor = "Grass",
        Tiles = [Flat("Grass"), Flat("Stone"), Flat("Grass"), Flat("Grass")]
    };

    [TestMethod]
    public void LightsAndLoopsApplyToEverySelectedCellAsOneUndoStep()
    {
        using var documents = CreateSession(3, 1);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        editor.SelectCells([(0, 0), (2, 0)]);
        var before = documents.Area.ToBytes();
        var refreshes = 0;
        editor.SceneRefreshRequested += () => refreshes++;

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetMainLight(2, 7));
        Assert.AreEqual(1, refreshes);
        Assert.AreEqual(7, editor.ReadTileValues(0, 0)!.Value.MainLight2);
        Assert.AreEqual(7, editor.ReadTileValues(2, 0)!.Value.MainLight2);
        Assert.AreEqual(0, editor.ReadTileValues(1, 0)!.Value.MainLight2);
        Assert.IsTrue(documents.UndoLatest());
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
        Assert.IsTrue(documents.RedoLatest());
        Assert.AreEqual(7, editor.ReadTileValues(2, 0)!.Value.MainLight2);

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetAnimationLoop(3, false));
        Assert.IsFalse(editor.ReadTileValues(0, 0)!.Value.AnimationLoop3);
        Assert.IsTrue(editor.ReadTileValues(1, 0)!.Value.AnimationLoop3);
        Assert.AreEqual(AreaTileEditOutcome.NoChange, editor.SetAnimationLoop(3, false));
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetSourceLight(1, 4, [(1, 0)]));
        Assert.AreEqual(4, editor.ReadTileValues(1, 0)!.Value.SourceLight1);
        Assert.AreEqual(0, editor.ReadTileValues(0, 0)!.Value.SourceLight1);
    }

    [TestMethod]
    public void OrientationAndHeightEditsValidateAndUndo()
    {
        using var documents = CreateSession(2, 1);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        editor.SelectCells([(0, 0), (1, 0)]);
        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.SetOrientation(4));
        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.SetHeight(-1));
        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.SetMainLight(3, 1));
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetOrientation(3));
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetHeight(2));
        Assert.AreEqual(3, editor.ReadTileValues(1, 0)!.Value.Orientation);
        Assert.AreEqual(2, editor.ReadTileValues(0, 0)!.Value.HeightLevel);
        Assert.IsTrue(documents.UndoLatest());
        Assert.AreEqual(0, editor.ReadTileValues(0, 0)!.Value.HeightLevel);
        Assert.AreEqual(3, editor.ReadTileValues(0, 0)!.Value.Orientation);
    }

    [TestMethod]
    public void MissingLightFieldsReadAsDefaultsAndAreNotWrittenUnlessChanged()
    {
        using var documents = CreateSession(1, 1, stripLighting: true);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        editor.SelectCell((0, 0));
        var values = editor.ReadTileValues(0, 0)!.Value;
        Assert.AreEqual(0, values.MainLight1);
        Assert.IsTrue(values.AnimationLoop1);
        var before = documents.Area.ToBytes();
        Assert.AreEqual(AreaTileEditOutcome.NoChange, editor.SetMainLight(1, 0));
        Assert.AreEqual(AreaTileEditOutcome.NoChange, editor.SetAnimationLoop(1, true));
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SetMainLight(1, 5));
        Assert.AreEqual(5, editor.ReadTileValues(0, 0)!.Value.MainLight1);
    }

    [TestMethod]
    public void VariantListingSelectionAndSteppingKeepTopology()
    {
        using var documents = CreateSession(2, 1, tileIds: [0, 1]);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        var variants = editor.GetVariants(0, 0);
        CollectionAssert.AreEqual(new[] { 0, 2, 3 }, variants.Candidates.Select(candidate => candidate.TileId).ToArray());
        Assert.AreEqual(0, variants.CurrentIndex);
        Assert.IsTrue(variants.HasAlternatives);
        Assert.IsFalse(editor.GetVariants(1, 0).HasAlternatives);

        editor.SelectCells([(0, 0), (1, 0)]);
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.StepVariant(-1));
        Assert.AreEqual(3, editor.ReadTileValues(0, 0)!.Value.TileId);
        Assert.AreEqual(1, editor.ReadTileValues(1, 0)!.Value.TileId);
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.SelectVariant(0, 0, 1));
        Assert.AreEqual(2, editor.ReadTileValues(0, 0)!.Value.TileId);
        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.SelectVariant(0, 0, 3));
        Assert.IsTrue(documents.UndoLatest());
        Assert.AreEqual(3, editor.ReadTileValues(0, 0)!.Value.TileId);
    }

    [TestMethod]
    public void ResizeGrowKeepsTilesAtShiftedPositionsAndShiftsInstances()
    {
        using var documents = CreateSession(2, 2, tileIds: [10, 11, 12, 13]);
        var instances = new AreaInstanceEditor(documents);
        instances.Add(ModuleResourceType.Utc, Instance("c", 5f, 5f), "note");
        instances.Add(ModuleResourceType.Utp, Instance("p", 15f, 5f, placeable: true));
        var resize = new AreaResizeEditor(documents, _ => Tileset);
        var area = new AreDocument(documents.Area.Document);
        var originals = area.Tiles.ToArray();
        var originalBytes = originals.Select(Fingerprint).ToArray();

        var preview = resize.Preview(4, 3, AreaResizeAnchor.NorthEast);
        Assert.AreEqual((2, 1), (preview.ColumnOffset, preview.RowOffset));
        Assert.AreEqual(8, preview.AddedTileCount);
        Assert.IsFalse(preview.RemovesInstances);

        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(4, 3, AreaResizeAnchor.NorthEast));
        Assert.AreEqual(4, area.Width);
        Assert.AreEqual(3, area.Height);
        Assert.AreEqual(12, area.Tiles.Count);
        // old (0,0) -> new (2,1); old (1,1) -> new (3,2)
        Assert.AreSame(originals[0], area.Tiles[1 * 4 + 2]);
        Assert.AreEqual(originalBytes[0], Fingerprint(area.Tiles[1 * 4 + 2]));
        Assert.AreEqual(13, AreaTiles.StateAt(area, 3, 2)!.Value.TileId);
        Assert.AreEqual(0, AreaTiles.StateAt(area, 0, 0)!.Value.TileId);
        Assert.AreEqual(25f, CreatureX(documents));
        Assert.AreEqual(15f, documents.Instances.Document.Root.Get("Creature List").Elements![0].Get("YPosition").GetSingle());
        Assert.AreEqual(35f, documents.Instances.Document.Root.Get("Placeable List").Elements![0].Get("X").GetSingle());

        var undone = documents.UndoLatest();
        Assert.IsTrue(undone);
        Assert.AreEqual(2, area.Width);
        Assert.AreEqual(5f, CreatureX(documents));
        Assert.AreEqual(1, documents.Comments.Document.Root.Get("Creature List").Elements!.Count);
    }

    [TestMethod]
    public void ResizeShrinkReportsAndRemovesOutOfBoundsInstancesWithTheirComments()
    {
        using var documents = CreateSession(3, 3);
        var instances = new AreaInstanceEditor(documents);
        instances.Add(ModuleResourceType.Utc, Instance("keep", 25f, 25f), "keep note");
        instances.Add(ModuleResourceType.Utc, Instance("drop", 5f, 5f), "drop note");
        instances.Add(ModuleResourceType.Utw, Instance("wp", 25f, 5f), "wp note");
        var resize = new AreaResizeEditor(documents, _ => Tileset);

        // Anchor SouthWest keeps the south-west tiles: shrinking removes east and north.
        var preview = resize.Preview(2, 2, AreaResizeAnchor.SouthWest);
        Assert.AreEqual(5, preview.RemovedTileCount);
        CollectionAssert.AreEqual(new[] { "keep", "wp" }, preview.RemovedInstances.Select(item => item.Tag).ToArray());

        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 2, AreaResizeAnchor.SouthWest));
        var creatures = documents.Instances.Document.Root.Get("Creature List").Elements!;
        Assert.AreEqual(1, creatures.Count);
        Assert.AreEqual("drop", creatures[0].Get("Tag").GetString());
        Assert.AreEqual("drop note", documents.Comments.Document.Root.Get("Creature List").Elements![0].Get("Comment").GetString());
        Assert.AreEqual(0, documents.Instances.Document.Root.Get("WaypointList").Elements!.Count);
        Assert.AreEqual(0, documents.Comments.Document.Root.Get("WaypointList").Elements!.Count);

        Assert.IsTrue(documents.UndoLatest());
        Assert.AreEqual(2, documents.Instances.Document.Root.Get("Creature List").Elements!.Count);
        Assert.AreEqual(1, documents.Instances.Document.Root.Get("WaypointList").Elements!.Count);
        Assert.AreEqual(2, documents.Comments.Document.Root.Get("Creature List").Elements!.Count);
        Assert.AreEqual(3, new AreDocument(documents.Area.Document).Width);
    }

    [TestMethod]
    public void ResizeShrinkAtNorthEastShiftsSurvivorsSouthWest()
    {
        using var documents = CreateSession(3, 3);
        new AreaInstanceEditor(documents).Add(ModuleResourceType.Utc, Instance("c", 25f, 25f));
        var resize = new AreaResizeEditor(documents, _ => Tileset);
        Assert.AreEqual((-1, -1), resize.Preview(2, 2, AreaResizeAnchor.NorthEast) is { } p ? (p.ColumnOffset, p.RowOffset) : default);
        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 2, AreaResizeAnchor.NorthEast));
        Assert.AreEqual(15f, CreatureX(documents));
    }

    [TestMethod]
    public void ResizeCenterSplitsOddChangesTowardNorthEastAndValidatesLimits()
    {
        Assert.AreEqual((1, 0), AreaResizeEditor.OffsetFor(2, 2, 5, 2, AreaResizeAnchor.Center));
        Assert.AreEqual((0, 0), AreaResizeEditor.OffsetFor(3, 3, 2, 3, AreaResizeAnchor.Center));
        Assert.AreEqual((-1, 0), AreaResizeEditor.OffsetFor(4, 3, 2, 3, AreaResizeAnchor.Center));
        using var documents = CreateSession(2, 2);
        var resize = new AreaResizeEditor(documents, _ => Tileset);
        Assert.AreEqual(AreaTileEditOutcome.Rejected, resize.Apply(33, 2, AreaResizeAnchor.Center));
        Assert.AreEqual(AreaTileEditOutcome.Rejected, resize.Apply(0, 2, AreaResizeAnchor.Center));
        Assert.AreEqual(AreaTileEditOutcome.NoChange, resize.Apply(2, 2, AreaResizeAnchor.Center));
        Assert.IsFalse(documents.IsDirty);
    }

    [TestMethod]
    public void ResizeGrowNeedsAFillTileButExplicitFillWorks()
    {
        using var documents = CreateSession(1, 1);
        var resize = new AreaResizeEditor(documents, _ => null);
        Assert.AreEqual(AreaTileEditOutcome.MissingTileset, resize.Apply(2, 1, AreaResizeAnchor.West));
        Assert.IsFalse(documents.IsDirty);
        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 1, AreaResizeAnchor.West, new TileCandidate(9, 1)));
        var area = new AreDocument(documents.Area.Document);
        Assert.AreEqual(new PlacedTileState(9, 1, 0), AreaTiles.StateAt(area, 1, 0));
        Assert.AreEqual(1, area.Tiles[1].GetIntOrNull("Tile_AnimLoop1"));
    }

    [TestMethod]
    public void ResizeShiftsEncounterSpawnPointsButNotGeometryAndRemovesOutsideEncounters()
    {
        using var documents = CreateSession(2, 2);
        documents.ExecuteInstances("Add encounters", () =>
        {
            var root = documents.Instances.Document.Root;
            var list = JsonGffField.CreateList();
            root.Add("Encounter List", list);
            list.InsertElement(0, Encounter("in", 15f, 15f));
            list.InsertElement(1, Encounter("out", 5f, 5f));
        });
        var resize = new AreaResizeEditor(documents, _ => Tileset);
        var preview = resize.Preview(1, 1, AreaResizeAnchor.NorthEast);
        Assert.AreEqual("in", preview.RemovedInstances.Count == 1 ? "in" : "?");
        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(1, 1, AreaResizeAnchor.NorthEast));
        var left = documents.Instances.Document.Root.Get("Encounter List").Elements!;
        Assert.AreEqual(1, left.Count);
        Assert.AreEqual("in", left[0].Get("Tag").GetString());
        Assert.AreEqual(5f, left[0].Get("XPosition").GetSingle());
        var spawn = left[0].Get("SpawnPointList").Elements![0];
        Assert.AreEqual(6f, spawn.Get("X").GetSingle());
        Assert.AreEqual(3f, left[0].Get("Geometry").Elements![0].Get("PointX").GetSingle());
    }

    [TestMethod]
    public void ResizeMovesTheModuleEntryWithTheMapInTheSameUndoStep()
    {
        using var documents = CreateSession(3, 3);
        using var module = ModuleStartingIn("area", 25f, 25f);
        var entry = new ModuleEntryEditor(module);
        var notified = 0;
        entry.Changed += () => notified++;
        var resize = new AreaResizeEditor(documents, _ => Tileset, moduleEntry: entry);

        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 2, AreaResizeAnchor.NorthEast));

        Assert.AreEqual((15f, 15f, 1.5f), (entry.Document.EntryX, entry.Document.EntryY, entry.Document.EntryZ));
        Assert.AreEqual(1, notified);
        Assert.IsTrue(documents.UndoLatest(), "the resize and the start move are one step");
        Assert.AreEqual((25f, 25f), (entry.Document.EntryX, entry.Document.EntryY));
        Assert.AreEqual(3, new AreDocument(documents.Area.Document).Width);
        Assert.IsTrue(documents.RedoLatest());
        Assert.AreEqual((15f, 15f), (entry.Document.EntryX, entry.Document.EntryY));
    }

    [TestMethod]
    public void AnEntryTheShrinkCutsAwayLandsOnTheNearestEdgeTile()
    {
        using var documents = CreateSession(3, 3);
        using var module = ModuleStartingIn("AREA", 3f, 25f);
        var entry = new ModuleEntryEditor(module);
        var resize = new AreaResizeEditor(documents, _ => Tileset, moduleEntry: entry);

        // The east edge stays: the west column, where the start stood, is removed.
        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 3, AreaResizeAnchor.East));

        Assert.AreEqual((5f, 25f), (entry.Document.EntryX, entry.Document.EntryY));
        Assert.IsTrue(entry.IsEntryDirty, "the entry was pulled onto the new west column");
        Assert.IsTrue(documents.UndoLatest());
        Assert.IsFalse(entry.IsEntryDirty);
    }

    [TestMethod]
    public void AnEntryInAnotherAreaOrNotMovedIsLeftAlone()
    {
        using var documents = CreateSession(3, 3);
        using var module = ModuleStartingIn("elsewhere", 25f, 25f);
        var entry = new ModuleEntryEditor(module);
        var resize = new AreaResizeEditor(documents, _ => Tileset, moduleEntry: entry);
        Assert.AreEqual(AreaTileEditOutcome.Changed, resize.Apply(2, 2, AreaResizeAnchor.NorthEast));
        Assert.IsFalse(entry.IsDirty);

        using var pinned = CreateSession(3, 3);
        using var here = ModuleStartingIn("area", 5f, 5f);
        var unmoved = new ModuleEntryEditor(here);
        Assert.AreEqual(AreaTileEditOutcome.Changed,
            new AreaResizeEditor(pinned, _ => Tileset, moduleEntry: unmoved).Apply(2, 2, AreaResizeAnchor.SouthWest));
        Assert.IsFalse(unmoved.IsDirty, "a south-west pin moves nothing that stays inside");
    }

    private static DocumentSession ModuleStartingIn(string area, float x, float y)
    {
        var document = new JsonGffDocument("IFO ", JsonGffField.CreateStruct(0).Struct!);
        var ifo = new IfoDocument(document);
        ifo.EntryArea = area;
        ifo.SetEntryPosition(x, y, 1.5f);
        return new DocumentSession("module.ifo", document);
    }

    private static float CreatureX(AreaDocumentEditSession documents) =>
        documents.Instances.Document.Root.Get("Creature List").Elements![0].Get("XPosition").GetSingle();

    private static string Fingerprint(JsonGffStruct tile) =>
        string.Join("|", tile.Entries.Select(entry => entry.Key + "=" + entry.Value.GetInteger()));

    private static TileDefinition Flat(string terrain) => new()
    { TopLeft = terrain, TopRight = terrain, BottomLeft = terrain, BottomRight = terrain };

    private static JsonGffField Scalar(GffFieldType type, string raw) =>
        JsonGffField.CreateScalar(type, Encoding.UTF8.GetBytes(raw));

    private static JsonGffField Float(float value) =>
        Scalar(GffFieldType.Float, value.ToString("R", CultureInfo.InvariantCulture));

    private static JsonGffStruct Instance(string tag, float x, float y, bool placeable = false)
    {
        var instance = JsonGffField.CreateStruct(0).Struct!;
        instance.Add("Tag", Scalar(GffFieldType.CExoString, "\"" + tag + "\""));
        instance.Add(placeable ? "X" : "XPosition", Float(x));
        instance.Add(placeable ? "Y" : "YPosition", Float(y));
        instance.Add(placeable ? "Z" : "ZPosition", Float(0f));
        return instance;
    }

    private static JsonGffStruct Encounter(string tag, float x, float y)
    {
        var encounter = Instance(tag, x, y);
        var geometry = JsonGffField.CreateList();
        var point = JsonGffField.CreateStruct(3).Struct!;
        point.Add("PointX", Float(3f));
        point.Add("PointY", Float(3f));
        geometry.Elements!.Add(point);
        encounter.Add("Geometry", geometry);
        var spawns = JsonGffField.CreateList();
        var spawn = JsonGffField.CreateStruct(0).Struct!;
        spawn.Add("X", Float(x + 1f));
        spawn.Add("Y", Float(y + 1f));
        spawns.Elements!.Add(spawn);
        encounter.Add("SpawnPointList", spawns);
        return encounter;
    }

    private static AreaDocumentEditSession CreateSession(
        int width, int height, IReadOnlyList<int>? tileIds = null, bool stripLighting = false)
    {
        var root = JsonGffField.CreateStruct(0).Struct!;
        root.Add("Width", Scalar(GffFieldType.Int, width.ToString(CultureInfo.InvariantCulture)));
        root.Add("Height", Scalar(GffFieldType.Int, height.ToString(CultureInfo.InvariantCulture)));
        root.Add("Tileset", Scalar(GffFieldType.ResRef, "\"test\""));
        var tiles = JsonGffField.CreateList();
        for (var i = 0; i < width * height; i++)
        {
            var tile = AreaTemplateFactory.CreateTileStruct(tileIds?[i] ?? 0, 0);
            if (stripLighting)
                foreach (var name in new[] { "Tile_MainLight1", "Tile_MainLight2", "Tile_SrcLight1", "Tile_SrcLight2",
                             "Tile_AnimLoop1", "Tile_AnimLoop2", "Tile_AnimLoop3" })
                    tile.Remove(name);
            tiles.Elements!.Add(tile);
        }
        root.Add("Tile_List", tiles);

        static JsonGffDocument Simple(string type, string name)
        {
            var simple = JsonGffField.CreateStruct(0).Struct!;
            simple.Add(name, Scalar(GffFieldType.CExoString, "\"\""));
            return new JsonGffDocument(type, simple);
        }

        return new AreaDocumentEditSession(
            new DocumentSession("area.are", new JsonGffDocument("ARE ", root)),
            new DocumentSession("area.git", Simple("GIT ", "Tag")),
            new DocumentSession("area.gic", Simple("GIC ", "Comment")));
    }
}
