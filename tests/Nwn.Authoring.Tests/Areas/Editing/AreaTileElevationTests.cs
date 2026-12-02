using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Areas.Tiles;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Formats.Tilesets;

namespace Nwn.Authoring.Tests.Areas.Editing;

/// <summary>
/// Raising and lowering a tile re-solves its neighbours into the tileset's cliff pieces, the way the
/// reference toolset raises ground, instead of lifting one tile and leaving open seams around it.
/// </summary>
[TestClass]
public sealed class AreaTileElevationTests
{
    private const int Flat = 0;
    private const int Edge = 1;
    private const int OuterCorner = 2;

    /// <summary>
    /// A rural-style tileset: one flat tile plus every cliff shape the base-game rural tileset uses
    /// (edge, outer corner, inner corner, and the diagonal saddle), all within one level.
    /// </summary>
    private static TilesetDefinition CliffTileset(string cliffTerrain = "Grass") => new()
    {
        Floor = "Grass",
        Terrains = [new TerrainDefinition("Grass", null, null), new TerrainDefinition("Water", null, null)],
        Tiles =
        [
            Tile("Grass"),
            Tile(cliffTerrain, topLeft: 1, topRight: 1),
            Tile(cliffTerrain, topLeft: 1),
            Tile(cliffTerrain, topLeft: 1, topRight: 1, bottomLeft: 1),
            Tile(cliffTerrain, topLeft: 1, bottomRight: 1),
            Tile("Water"),
        ]
    };

    [TestMethod]
    public void RaisingATileBuildsCliffNeighboursAndUndoesAsOneEdit()
    {
        using var documents = CreateSession(3, 3);
        var editor = new AreaTileEditor(documents, _ => CliffTileset());
        var area = new AreDocument(documents.Area.Document);
        var before = documents.Area.ToBytes();
        editor.SelectCell((1, 1));

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(1));

        Assert.AreEqual(new PlacedTileState(Flat, 0, 1), AreaTiles.StateAt(area, 1, 1));
        foreach (var (column, row) in new[] { (1, 0), (0, 1), (2, 1), (1, 2) })
        {
            Assert.AreEqual(Edge, AreaTiles.StateAt(area, column, row)!.Value.TileId, $"edge cell ({column},{row})");
            Assert.AreEqual(0, AreaTiles.StateAt(area, column, row)!.Value.HeightLevel);
        }

        foreach (var (column, row) in new[] { (0, 0), (2, 0), (0, 2), (2, 2) })
            Assert.AreEqual(OuterCorner, AreaTiles.StateAt(area, column, row)!.Value.TileId, $"corner cell ({column},{row})");

        AssertVerticesAgree(area, CliffTileset());
        Assert.IsTrue(documents.UndoLatest());
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
    }

    [TestMethod]
    public void RaisingTwiceWidensTheHillInsteadOfAskingForATwoLevelCliff()
    {
        using var documents = CreateSession(5, 5);
        var tileset = CliffTileset();
        var editor = new AreaTileEditor(documents, _ => tileset);
        var area = new AreDocument(documents.Area.Document);
        editor.SelectCell((2, 2));

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(1));
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(1));

        Assert.AreEqual(new PlacedTileState(Flat, 0, 2), AreaTiles.StateAt(area, 2, 2));
        Assert.AreEqual(1, AreaTiles.StateAt(area, 1, 2)!.Value.HeightLevel);
        Assert.AreEqual(0, AreaTiles.StateAt(area, 0, 2)!.Value.HeightLevel);
        AssertVerticesAgree(area, tileset);

        // Lowering digs only the selected cell: it cannot know which neighbours a raise pulled up.
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(-1));
        Assert.AreEqual(new PlacedTileState(Flat, 0, 1), AreaTiles.StateAt(area, 2, 2));
        AssertVerticesAgree(area, tileset);
    }

    [TestMethod]
    public void RaisingThenLoweringRestoresFlatGround()
    {
        using var documents = CreateSession(5, 5);
        var editor = new AreaTileEditor(documents, _ => CliffTileset());
        var area = new AreDocument(documents.Area.Document);
        editor.SelectCell((2, 2));

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(1));
        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(-1));

        for (var row = 0; row < 5; row++)
        for (var column = 0; column < 5; column++)
            Assert.AreEqual(new PlacedTileState(Flat, 0, 0), AreaTiles.StateAt(area, column, row), $"cell ({column},{row})");
    }

    [TestMethod]
    public void LoweringATileAnOlderToolLiftedAloneSettlesItWithoutTouchingItsNeighbours()
    {
        using var documents = CreateSession(3, 3);
        var editor = new AreaTileEditor(documents, _ => CliffTileset());
        var area = new AreDocument(documents.Area.Document);
        documents.ExecuteArea("Lift alone", () => AreaTiles.SetHeightLevel(area, 1, 1, 1));
        editor.SelectCell((1, 1));

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.AdjustSelectedHeight(-1));

        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 3; column++)
            Assert.AreEqual(new PlacedTileState(Flat, 0, 0), AreaTiles.StateAt(area, column, row), $"cell ({column},{row})");
    }

    [TestMethod]
    public void TilesetWithoutHeightTransitionsRefusesWithoutWriting()
    {
        using var documents = CreateSession(3, 3);
        var flatOnly = new TilesetDefinition { Floor = "Grass", Tiles = [Tile("Grass")] };
        var editor = new AreaTileEditor(documents, _ => flatOnly);
        var before = documents.Area.ToBytes();
        editor.SelectCell((1, 1));

        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.AdjustSelectedHeight(1));

        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
        Assert.IsFalse(documents.CanUndoArea);
    }

    [TestMethod]
    public void NeighbourWithNoFittingCliffPieceRefusesTheWholeRaise()
    {
        // Cliff pieces exist only for Grass; a Water neighbour cannot take one.
        using var documents = CreateSession(3, 1, tileId: Flat);
        var area = new AreDocument(documents.Area.Document);
        documents.ExecuteArea("Water", () => AreaTiles.SetTile(area, 2, 0, 5, 0));
        var editor = new AreaTileEditor(documents, _ => CliffTileset());
        var before = documents.Area.ToBytes();
        editor.SelectCell((1, 0));

        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.AdjustSelectedHeight(1));

        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
    }

    [TestMethod]
    public void LoweringBelowTheMinimumIsRefused()
    {
        using var documents = CreateSession(3, 3);
        var editor = new AreaTileEditor(documents, _ => CliffTileset());
        editor.SelectCell((1, 1));

        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.AdjustSelectedHeight(-1));
        Assert.IsFalse(documents.CanUndoArea);
    }

    [TestMethod]
    public void ThePaletteOffersRaiseLowerOnlyForTilesetsWithCliffs()
    {
        var withCliffs = TilePaletteBuilder.Build(CliffTileset());
        var flatOnly = TilePaletteBuilder.Build(new TilesetDefinition
        {
            Floor = "Grass",
            Terrains = [new TerrainDefinition("Grass", null, null)],
            Tiles = [Tile("Grass")]
        });

        var brush = withCliffs.Categories.Single(category => category.Name == TilePaletteBuilder.TerrainCategoryName)
            .Entries.Single(entry => entry.IsElevation);
        Assert.AreEqual(TilePaletteBuilder.ElevationBrushLabel, brush.Label);
        Assert.AreEqual(Edge, brush.TileIds.Single(), "the thumbnail is a cliff edge piece");
        Assert.IsNull(brush.Terrain);
        Assert.IsNull(brush.Crosser);
        Assert.IsFalse(flatOnly.Categories.SelectMany(category => category.Entries).Any(entry => entry.IsElevation));
    }

    [TestMethod]
    public void TheRaiseLowerBrushRaisesAVertexOnClickAndLowersItOnTheSecondClick()
    {
        using var documents = CreateSession(4, 4);
        var tileset = CliffTileset();
        var editor = new AreaTileEditor(documents, _ => tileset);
        var area = new AreDocument(documents.Area.Document);
        var brush = TilePaletteBuilder.Build(tileset).Categories.SelectMany(category => category.Entries)
            .Single(entry => entry.IsElevation);

        Assert.IsTrue(editor.Arm(brush));
        Assert.IsTrue(editor.IsElevationBrush);
        Assert.IsTrue(editor.TargetsVertex, "the brush names a vertex, like the terrain brush");
        Assert.IsFalse(editor.CanRotate);
        Assert.IsTrue(editor.CanPlaceAt(2, 2));

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.CommitAt(2, 2));

        // Vertex (2,2) is the shared corner of cells (1,1), (2,1), (1,2) and (2,2).
        foreach (var (column, row) in new[] { (1, 1), (2, 1), (1, 2), (2, 2) })
        {
            Assert.AreEqual(OuterCorner, AreaTiles.StateAt(area, column, row)!.Value.TileId, $"cell ({column},{row})");
            Assert.AreEqual(0, AreaTiles.StateAt(area, column, row)!.Value.HeightLevel);
        }

        Assert.AreEqual(new PlacedTileState(Flat, 0, 0), AreaTiles.StateAt(area, 0, 0));
        AssertVerticesAgree(area, tileset);
        Assert.IsTrue(editor.IsPlacementArmed, "the brush stays armed between clicks");

        Assert.AreEqual(AreaTileEditOutcome.Changed, editor.CommitSecondaryAt(2, 2));

        for (var row = 0; row < 4; row++)
        for (var column = 0; column < 4; column++)
            Assert.AreEqual(new PlacedTileState(Flat, 0, 0), AreaTiles.StateAt(area, column, row), $"cell ({column},{row})");
        Assert.IsTrue(documents.UndoLatest());
        Assert.AreEqual(OuterCorner, AreaTiles.StateAt(area, 1, 1)!.Value.TileId, "each click is its own undo step");
    }

    [TestMethod]
    public void TheBrushRefusesALowerBelowTheMinimumAndReportsIt()
    {
        using var documents = CreateSession(3, 3);
        var tileset = CliffTileset();
        var editor = new AreaTileEditor(documents, _ => tileset);
        var rejected = 0;
        editor.PaintRejected += () => rejected++;
        Assert.IsTrue(editor.Arm(TilePaletteBuilder.Build(tileset).Categories.SelectMany(category => category.Entries)
            .Single(entry => entry.IsElevation)));
        var before = documents.Area.ToBytes();

        Assert.AreEqual(AreaTileEditOutcome.Rejected, editor.CommitSecondaryAt(1, 1));

        Assert.AreEqual(1, rejected);
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());
        Assert.AreEqual(AreaTileEditOutcome.NoChange, new AreaTileEditor(documents, _ => tileset).CommitSecondaryAt(1, 1),
            "with no brush armed a right click does nothing");
    }

    [TestMethod]
    public void TheBrushCanSettleALoneLiftedTileFromAnyOfItsCorners()
    {
        var tileset = CliffTileset();
        var brush = TilePaletteBuilder.Build(tileset).Categories.SelectMany(category => category.Entries)
            .Single(entry => entry.IsElevation);
        foreach (var (column, row) in new[] { (1, 1), (2, 1), (1, 2), (2, 2) })
        {
            using var documents = CreateSession(3, 3);
            var area = new AreDocument(documents.Area.Document);
            documents.ExecuteArea("Lift alone", () => AreaTiles.SetHeightLevel(area, 1, 1, 1));
            var editor = new AreaTileEditor(documents, _ => tileset);
            Assert.IsTrue(editor.Arm(brush));

            Assert.AreEqual(AreaTileEditOutcome.Changed, editor.CommitSecondaryAt(column, row),
                $"lowering corner vertex ({column},{row}) of the lifted tile");
        }
    }

    [TestMethod]
    public void APaletteForATilesetWithNegativeCornerHeightsStillOffersTheBrush()
    {
        var sunken = new TilesetDefinition
        {
            Floor = "Grass",
            Terrains = [new TerrainDefinition("Grass", null, null)],
            Tiles = [Tile("Grass"), Tile("Grass", topLeft: -1)]
        };

        var brush = TilePaletteBuilder.Build(sunken).Categories.SelectMany(category => category.Entries)
            .Single(entry => entry.IsElevation);

        Assert.AreEqual(1, brush.TileIds.Single());
    }

    [TestMethod]
    public void MaxCornerRiseReadsTheTallestTile()
    {
        Assert.AreEqual(1, TilePainter.MaxCornerRise(CliffTileset()));
        Assert.AreEqual(0, TilePainter.MaxCornerRise(new TilesetDefinition { Tiles = [Tile("Grass")] }));
    }

    /// <summary>Every grid vertex reads the same absolute height from each cell that meets there.</summary>
    private static void AssertVerticesAgree(AreDocument area, TilesetDefinition tileset)
    {
        var width = AreaTiles.Width(area);
        var height = AreaTiles.Height(area);
        var seen = new Dictionary<(int, int), (int Height, int Column, int Row)>();
        for (var row = 0; row < height; row++)
        for (var column = 0; column < width; column++)
        {
            var state = AreaTiles.StateAt(area, column, row)!.Value;
            var definition = tileset.Tiles[state.TileId];
            foreach (var (corner, vertex) in new[]
                     {
                         (TileCorner.SouthWest, (column, row)),
                         (TileCorner.SouthEast, (column + 1, row)),
                         (TileCorner.NorthWest, (column, row + 1)),
                         (TileCorner.NorthEast, (column + 1, row + 1)),
                     })
            {
                var absolute = state.HeightLevel + TileAdjacency.WorldCornerHeight(definition, state.Orientation, corner);
                if (seen.TryGetValue(vertex, out var earlier))
                    Assert.AreEqual(earlier.Height, absolute,
                        $"vertex {vertex}: cell ({earlier.Column},{earlier.Row}) and cell ({column},{row}) disagree");
                else
                    seen[vertex] = (absolute, column, row);
            }
        }
    }

    private static TileDefinition Tile(
        string terrain, int topLeft = 0, int topRight = 0, int bottomLeft = 0, int bottomRight = 0) => new()
    {
        TopLeft = terrain, TopRight = terrain, BottomLeft = terrain, BottomRight = terrain,
        TopLeftHeight = topLeft, TopRightHeight = topRight, BottomLeftHeight = bottomLeft, BottomRightHeight = bottomRight,
        PathNode = "A"
    };

    private static AreaDocumentEditSession CreateSession(int width, int height, int tileId = Flat)
    {
        static JsonGffField Int(int value) =>
            JsonGffField.CreateScalar(GffFieldType.Int, Encoding.ASCII.GetBytes(value.ToString()));

        var areaRoot = JsonGffField.CreateStruct(0).Struct!;
        areaRoot.Add("Width", Int(width));
        areaRoot.Add("Height", Int(height));
        areaRoot.Add("Tileset", JsonGffField.CreateScalar(GffFieldType.ResRef, Encoding.UTF8.GetBytes("\"test\"")));
        var tiles = JsonGffField.CreateList();
        for (var i = 0; i < width * height; i++)
        {
            var tile = JsonGffField.CreateStruct((uint)i).Struct!;
            tile.Add("Tile_ID", Int(tileId));
            tile.Add("Tile_Orientation", Int(0));
            tile.Add("Tile_Height", Int(0));
            tiles.Elements!.Add(tile);
        }
        areaRoot.Add("Tile_List", tiles);

        static JsonGffDocument CreateSimple(string type, string name)
        {
            var root = JsonGffField.CreateStruct(0).Struct!;
            root.Add(name, JsonGffField.CreateScalar(GffFieldType.CExoString, Encoding.UTF8.GetBytes("\"\"")));
            return new JsonGffDocument(type, root);
        }

        return new AreaDocumentEditSession(
            new DocumentSession("area.are", new JsonGffDocument("ARE ", areaRoot)),
            new DocumentSession("area.git", CreateSimple("GIT ", "Tag")),
            new DocumentSession("area.gic", CreateSimple("GIC ", "Comment")));
    }
}
