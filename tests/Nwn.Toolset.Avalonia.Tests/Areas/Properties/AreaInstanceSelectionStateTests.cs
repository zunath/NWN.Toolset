using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;
using Nwn.Toolset.Avalonia.Areas.Properties;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas.Properties;

[TestClass]
public sealed class AreaInstanceSelectionStateTests
{
    private const string PlaceableList = "Placeable List";

    [TestMethod]
    public void SelectingAPlaceableShowsItsBearingInDegreesWithoutChangingTheFile()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 1.5707964f);
        var before = documents.Instances.ToBytes();
        var position = documents.Instances.UndoStack.Position;
        var section = Section(documents);

        section.SelectedRow = section.Rows.Single();

        Assert.AreEqual(90.0, section.DetailFacingDegrees, 1e-4);
        Assert.IsTrue(section.HasFacing);
        CollectionAssert.AreEqual(before, documents.Instances.ToBytes());
        Assert.AreEqual(position, documents.Instances.UndoStack.Position, "No undo step may be recorded.");
    }

    [TestMethod]
    public void EditingTheAngleWritesABearingWrapsAndIsOneUndoStep()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 0f);
        var descriptions = new List<string>();
        var section = Section(documents, descriptions);
        section.SelectedRow = section.Rows.Single();

        section.DetailFacingDegrees = 400;

        Assert.AreEqual(40.0, section.DetailFacingDegrees, 1e-4);
        var instance = Placeables(documents)[0];
        Assert.AreEqual(40.0 * Math.PI / 180.0, instance.GetSingleOrNull("Bearing")!.Value, 1e-5);
        CollectionAssert.AreEqual(new[] { "Rotate Placeables instance" }, descriptions);
        Assert.AreEqual(Math.Cos(40.0 * Math.PI / 180.0), section.DetailXOrientation, 1e-4,
            "The vector boxes follow the angle so the two never disagree.");

        Assert.IsTrue(documents.UndoInstances());
        Assert.AreEqual(0f, instance.GetSingleOrNull("Bearing"));
    }

    [TestMethod]
    public void RecommittingTheDisplayedAngleOrPositionDoesNotWriteTheFile()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 0.6283185f, x: 111.73f);
        var position = documents.Instances.UndoStack.Position;
        var section = Section(documents);
        section.SelectedRow = section.Rows.Single();

        // A box shows 111.730 and 36.0, and a focus-out re-parses that text.
        section.DetailX = 111.73;
        section.DetailFacingDegrees = Math.Round(section.DetailFacingDegrees, 1);

        Assert.AreEqual(position, documents.Instances.UndoStack.Position, "No undo step may be recorded.");
    }

    [TestMethod]
    public void AVectorKindStoresTheSameUnitVectorAsBefore()
    {
        using var documents = NativeTestDocuments.CreateArea();
        documents.ExecuteInstances("seed", () =>
        {
            var list = JsonGffField.CreateList();
            documents.Instances.Document.Root.Add("Creature List", list);
            list.InsertElement(0, NativeTestDocuments.Placement("npc", "npc_tpl"));
            new GicDocument(documents.Comments.Document).InsertBlankComment("Creature List", ModuleResourceType.Utc, 0, 1);
        });
        var section = new AreaInstanceSectionViewModel("Creatures", "Creature List", ModuleResourceType.Utc, Host(documents));
        section.SelectedRow = section.Rows.Single();

        section.DetailFacingDegrees = 90;

        var instance = documents.Instances.Document.Root.Get("Creature List").Elements![0];
        Assert.AreEqual(0f, instance.GetSingleOrNull("XOrientation"));
        Assert.AreEqual(1f, instance.GetSingleOrNull("YOrientation"));
    }

    [TestMethod]
    public void ThePlaceableTransformIsCreatedOnFirstEditAndRemovedByReset()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 0f);
        var descriptions = new List<string>();
        var section = Section(documents, descriptions);
        section.SelectedRow = section.Rows.Single();
        var instance = Placeables(documents)[0];

        Assert.IsTrue(section.SupportsVisualTransform);
        Assert.IsFalse(section.TransformExpanded, "A plain placement keeps the group collapsed.");
        Assert.IsNull(instance.GetOrNull("VisualTransform"));

        section.DetailUniformScale = 2;

        Assert.AreEqual(3, instance.Get("VisualTransform").Struct!.Entries.Count);
        Assert.IsTrue(section.HasCustomTransform);
        Assert.AreEqual(2.0, section.DetailScaleY);

        section.DetailRotateZ = 30;
        section.DetailTranslateZ = 0.25;
        CollectionAssert.AreEqual(
            new[] { "Transform Placeables instance", "Transform Placeables instance", "Transform Placeables instance" },
            descriptions);

        section.ResetTransformCommand.Execute(null);

        Assert.IsNull(instance.GetOrNull("VisualTransform"));
        Assert.IsFalse(section.HasCustomTransform);
        Assert.AreEqual(1.0, section.DetailUniformScale);

        Assert.IsTrue(documents.UndoInstances());
        section.RefreshFromDocument();
        Assert.AreEqual(2.0, section.DetailUniformScale, "Undo of the reset brings the transform back.");
    }

    [TestMethod]
    public void AnInstanceWithACustomTransformOpensTheGroupAndAnUnevenScaleUnlocksIt()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 0f);
        documents.ExecuteInstances("scale", () => InstanceVisualTransform.SetComponent(
            Placeables(documents)[0], InstanceVisualTransformComponent.ScaleZ, 3));
        var section = Section(documents);

        section.SelectedRow = section.Rows.Single();

        Assert.IsTrue(section.TransformExpanded);
        Assert.IsFalse(section.IsScaleLocked);
    }

    [TestMethod]
    public void AnInvalidScaleIsRefusedAndRestored()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "crate", bearing: 0f);
        var section = Section(documents);
        section.SelectedRow = section.Rows.Single();

        section.DetailScaleX = 0;

        Assert.AreEqual(1.0, section.DetailScaleX);
        Assert.IsNull(Placeables(documents)[0].GetOrNull("VisualTransform"));
    }

    [TestMethod]
    public void ACommentIsReadFromAndWrittenToTheAlignedGicRowAsOneUndoStep()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "a", bearing: 0f);
        AddPlaceable(documents, "b", bearing: 0f);
        documents.ExecuteInstances("comment seed", () =>
            new GicDocument(documents.Comments.Document).SetCommentAt(PlaceableList, ModuleResourceType.Utp, 1, "existing"));
        var descriptions = new List<string>();
        var section = Section(documents, descriptions);

        section.SelectedRow = section.Rows[1];
        Assert.AreEqual("existing", section.DetailComment);

        section.SelectedRow = section.Rows[0];
        Assert.AreEqual(string.Empty, section.DetailComment);
        section.DetailComment = "line one\nline two";

        var comments = Comments(documents);
        Assert.AreEqual(2, comments.Count, "The comment list stays aligned with the instance list.");
        Assert.AreEqual("line one\nline two", GicDocument.GetComment(comments[0]));
        Assert.AreEqual("existing", GicDocument.GetComment(comments[1]));
        CollectionAssert.AreEqual(new[] { "Edit Placeables comment" }, descriptions);
        Assert.IsTrue(documents.IsCommentsDirty);

        Assert.IsTrue(documents.UndoInstances());
        Assert.AreEqual(string.Empty, GicDocument.GetComment(Comments(documents)[0]));
        section.RefreshFromDocument();
        Assert.AreEqual(string.Empty, section.DetailComment);
    }

    [TestMethod]
    public void WritingTheSameOrAnEmptyCommentLeavesBothDocumentsUntouched()
    {
        using var documents = NativeTestDocuments.CreateArea();
        AddPlaceable(documents, "a", bearing: 0f);
        var section = Section(documents);
        section.SelectedRow = section.Rows.Single();
        var before = documents.Comments.ToBytes();
        var position = documents.Instances.UndoStack.Position;

        section.DetailComment = string.Empty;

        CollectionAssert.AreEqual(before, documents.Comments.ToBytes());
        Assert.AreEqual(position, documents.Instances.UndoStack.Position, "No undo step may be recorded.");
    }

    [TestMethod]
    public void ACommentOnAShortGicListPadsBlankRowsInsteadOfMisaligning()
    {
        using var documents = NativeTestDocuments.CreateArea();
        documents.ExecuteInstances("seed", () =>
        {
            var list = JsonGffField.CreateList();
            documents.Instances.Document.Root.Add(PlaceableList, list);
            list.InsertElement(0, Placeable("a", 0f));
            list.InsertElement(1, Placeable("b", 0f));
        });
        var section = Section(documents);
        section.SelectedRow = section.Rows[1];

        section.DetailComment = "second";

        var comments = Comments(documents);
        Assert.AreEqual(2, comments.Count);
        Assert.AreEqual(string.Empty, GicDocument.GetComment(comments[0]));
        Assert.AreEqual("second", GicDocument.GetComment(comments[1]));
    }

    private static AreaInstanceSectionHost Host(AreaDocumentEditSession documents, List<string>? descriptions = null) =>
        new()
        {
            Instances = documents.Instances,
            Comments = documents.Comments,
            RunEdit = (description, mutation) =>
            {
                descriptions?.Add(description);
                return documents.ExecuteInstances(description, mutation);
            },
            Blueprints = new FakeAreaInstanceBlueprintSource(),
        };

    private static AreaInstanceSectionViewModel Section(
        AreaDocumentEditSession documents, List<string>? descriptions = null) =>
        new("Placeables", PlaceableList, ModuleResourceType.Utp, Host(documents, descriptions));

    private static IReadOnlyList<JsonGffStruct> Placeables(AreaDocumentEditSession documents) =>
        documents.Instances.Document.Root.Get(PlaceableList).Elements!;

    private static IReadOnlyList<JsonGffStruct> Comments(AreaDocumentEditSession documents) =>
        documents.Comments.Document.Root.Get(PlaceableList).Elements!;

    private static JsonGffStruct Placeable(string tag, float bearing, float x = 0f) => NativeTestDocuments.Struct(
        ("Tag", NativeTestDocuments.Text(GffFieldType.CExoString, tag)),
        ("TemplateResRef", NativeTestDocuments.Text(GffFieldType.ResRef, tag + "_tpl")),
        ("X", NativeTestDocuments.Float(x)),
        ("Y", NativeTestDocuments.Float(0f)),
        ("Z", NativeTestDocuments.Float(0f)),
        ("Bearing", NativeTestDocuments.Float(bearing)));

    private static void AddPlaceable(
        AreaDocumentEditSession documents, string tag, float bearing, float x = 0f)
    {
        documents.ExecuteInstances("seed", () =>
        {
            var list = documents.Instances.Document.Root.GetOrNull(PlaceableList);
            if (list == null)
            {
                list = JsonGffField.CreateList();
                documents.Instances.Document.Root.Add(PlaceableList, list);
            }

            list.InsertElement(list.Elements!.Count, Placeable(tag, bearing, x));
            new GicDocument(documents.Comments.Document).InsertBlankComment(
                PlaceableList, ModuleResourceType.Utp, list.Elements.Count - 1, list.Elements.Count);
        });
    }
}
