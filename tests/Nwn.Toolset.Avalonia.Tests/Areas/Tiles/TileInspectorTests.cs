using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Formats.TwoDa;
using Nwn.Formats.Tilesets;
using Nwn.Toolset.Avalonia.Areas.Tiles;
using Nwn.Toolset.Avalonia.Areas.Tiles.Views;
using Nwn.Toolset.Avalonia.Localization;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Tiles;

[TestClass]
public sealed class TileInspectorTests
{
    private static readonly TilesetDefinition Tileset = new()
    {
        Tiles = [Flat("Grass"), Flat("Stone"), Flat("Grass")]
    };

    [TestMethod]
    public void TheEnglishCatalogCoversEveryId()
    {
        foreach (var id in Enum.GetValues<TileInspectorStringId>())
            Assert.IsFalse(string.IsNullOrEmpty(TileInspectorTexts.English.Get(id, "a", "b")), id.ToString());
        Assert.ThrowsExactly<ArgumentException>(() => new TileInspectorTexts(new Dictionary<TileInspectorStringId, string>()));
    }

    [TestMethod]
    public void TheTwoDaSourceUsesToolsetColumnsAndLabels()
    {
        var table = TwoDaReader.Read(
            "2DA V2.0\n\n RED GREEN BLUE LABEL TOOLSETRED TOOLSETGREEN TOOLSETBLUE\n" +
            "0 0.00 0.00 0.00 Black 0.00 0.00 0.00\n1 2.00 1.20 0.00 Amber 1.00 0.50 0.00\n2 1 1 1 **** 1 1 1\n");
        var colors = new TwoDaTileLightColorSource(table).GetColors();
        Assert.AreEqual(3, colors.Count);
        Assert.AreEqual("Amber", colors[1].Label);
        Assert.AreEqual(255, colors[1].Color.R);
        Assert.AreEqual(128, colors[1].Color.G);
        Assert.AreEqual("2", colors[2].Label);
    }

    [TestMethod]
    public void SingleSelectionShowsValuesAndEditsWriteOnlyOnUserChange()
    {
        using var documents = CreateSession(2, 1);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        using var inspector = Create(editor);
        var before = documents.Area.ToBytes();

        editor.SelectCell((1, 0));
        Assert.IsTrue(inspector.HasSelection);
        Assert.IsTrue(inspector.IsSingleTile);
        Assert.AreEqual("Tile 0", inspector.Title);
        Assert.AreEqual("Column 1, row 0", inspector.PositionText);
        Assert.AreEqual("model_0", inspector.ModelText);
        Assert.AreEqual(0, inspector.SelectedRotation);
        Assert.AreEqual(true, inspector.AnimationLoop1.IsOn);
        Assert.AreEqual("0 - Black", inspector.MainLight1.Selected!.Display);
        Assert.AreEqual("1 of 2", inspector.VariantText);
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());

        inspector.MainLight2.Selected = inspector.MainLight2.Options[1];
        inspector.SelectedRotation = 2;
        inspector.HeightValue = 3;
        inspector.AnimationLoop2.IsOn = false;
        var values = editor.ReadTileValues(1, 0)!.Value;
        Assert.AreEqual((1, 2, 3, false), (values.MainLight2, values.Orientation, values.HeightLevel, values.AnimationLoop2));
        Assert.AreEqual(0, editor.ReadTileValues(0, 0)!.Value.Orientation);

        inspector.NextVariantCommand.Execute(null);
        Assert.AreEqual(2, editor.ReadTileValues(1, 0)!.Value.TileId);
        Assert.AreEqual("2 of 2", inspector.VariantText);
        Assert.IsTrue(documents.UndoLatest());
        inspector.Refresh();
        Assert.AreEqual("1 of 2", inspector.VariantText);
    }

    [TestMethod]
    public void MixedSelectionStaysBlankUntilTheUserChangesThatControl()
    {
        using var documents = CreateSession(2, 1);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        editor.SelectCell((0, 0));
        editor.SetMainLight(1, 2);
        editor.SelectCells([(0, 0), (1, 0)]);
        using var inspector = Create(editor);
        var before = documents.Area.ToBytes();

        Assert.AreEqual("2 tiles selected", inspector.Title);
        Assert.IsNull(inspector.MainLight1.Selected);
        Assert.IsNotNull(inspector.MainLight2.Selected);
        Assert.IsTrue(inspector.HasMixedValues);
        Assert.AreEqual(string.Empty, inspector.VariantText);
        inspector.Refresh();
        CollectionAssert.AreEqual(before, documents.Area.ToBytes());

        inspector.MainLight1.Selected = inspector.MainLight1.Options[3];
        Assert.AreEqual(3, editor.ReadTileValues(0, 0)!.Value.MainLight1);
        Assert.AreEqual(3, editor.ReadTileValues(1, 0)!.Value.MainLight1);
        Assert.IsNotNull(inspector.MainLight1.Selected);
        Assert.IsFalse(inspector.HasMixedValues);
        Assert.IsTrue(documents.UndoLatest());
        inspector.Refresh();
        Assert.IsNull(inspector.MainLight1.Selected);
    }

    [TestMethod]
    public async Task TheViewLoadsAndShowsTheSelection()
    {
        using var documents = CreateSession(1, 1);
        var editor = new AreaTileEditor(documents, _ => Tileset);
        editor.SelectCell((0, 0));
        using var inspector = Create(editor);
        await GraphTestRuntime.RunAsync(() => new TileInspectorView { DataContext = inspector }, window =>
        {
            var view = (TileInspectorView)window.Content!;
            Assert.AreEqual(4, view.GetVisualDescendants().OfType<ComboBox>().Count());
            Assert.AreEqual(3, view.GetVisualDescendants().OfType<CheckBox>().Count());
            Assert.AreEqual(1, view.GetVisualDescendants().OfType<ListBox>().Count());
        });
    }

    private static TileInspectorViewModel Create(AreaTileEditor editor) => new(
        editor,
        new TwoDaTileLightColorSource(TwoDaReader.Read(
            "2DA V2.0\n\n RED GREEN BLUE LABEL\n0 0 0 0 Black\n1 0.6 0.6 0.6 DimWhite\n2 1.2 1.2 1.2 White\n3 2 2 2 Bright\n")),
        id => "model_" + id);

    private static TileDefinition Flat(string terrain) => new()
    { TopLeft = terrain, TopRight = terrain, BottomLeft = terrain, BottomRight = terrain };

    private static JsonGffField Scalar(GffFieldType type, string raw) =>
        JsonGffField.CreateScalar(type, Encoding.UTF8.GetBytes(raw));

    private static AreaDocumentEditSession CreateSession(int width, int height)
    {
        var root = JsonGffField.CreateStruct(0).Struct!;
        root.Add("Width", Scalar(GffFieldType.Int, width.ToString(CultureInfo.InvariantCulture)));
        root.Add("Height", Scalar(GffFieldType.Int, height.ToString(CultureInfo.InvariantCulture)));
        root.Add("Tileset", Scalar(GffFieldType.ResRef, "\"test\""));
        var tiles = JsonGffField.CreateList();
        for (var i = 0; i < width * height; i++)
            tiles.Elements!.Add(AreaTemplateFactory.CreateTileStruct(0, 0));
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
