using System.Numerics;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Tests.Areas.Placement;

[TestClass]
public sealed class TriggerGeometryEditingTests
{
    [TestMethod]
    public void ReshapingOneVertexKeepsTheStoredHeightOfTheOthersAndUndoesAsOneEdit()
    {
        using var documents = CreateDocuments();
        var editor = new AreaInstanceEditor(documents);
        var trigger = NewTrigger(10f, 20f, 3f);
        editor.Add(ModuleResourceType.Utt, trigger);
        var before = documents.Instances.ToBytes();

        // The area view reports heights draped on the ground (here 9), which the file must not absorb.
        var points = InstanceFieldMap.GetTriggerGeometry(trigger).Select(p => new Vector3(p.X, p.Y, 9f)).ToList();
        points[2] = new Vector3(5f, 6f, 9f);

        Assert.IsTrue(editor.SetTriggerGeometry(0, points));

        var stored = InstanceFieldMap.GetTriggerGeometry(
            documents.Instances.Document.Root.Get("TriggerList").Elements![0]);
        Assert.HasCount(4, stored);
        Assert.AreEqual(0.025f, stored[0].Z, "Unmoved points keep their own stored Z.");
        Assert.AreEqual(new Vector3(5f, 6f, 9f), stored[2], "A moved point takes the reported position.");
        Assert.IsTrue(documents.UndoInstances());
        CollectionAssert.AreEqual(before, documents.Instances.ToBytes());
    }

    [TestMethod]
    public void InsertingAndRemovingVerticesChangesThePointCountButNeverBelowThree()
    {
        using var documents = CreateDocuments();
        var editor = new AreaInstanceEditor(documents);
        var trigger = NewTrigger(0f, 0f, 0f);
        editor.Add(ModuleResourceType.Utt, trigger);
        var square = InstanceFieldMap.GetTriggerGeometry(trigger).ToList();

        var withEdgePoint = square.ToList();
        withEdgePoint.Insert(1, new Vector3(0f, -1f, 0.025f));
        Assert.IsTrue(editor.SetTriggerGeometry(0, withEdgePoint));
        Assert.HasCount(5, InstanceFieldMap.GetTriggerGeometry(
            documents.Instances.Document.Root.Get("TriggerList").Elements![0]));

        var triangle = square.Take(3).ToList();
        Assert.IsTrue(editor.SetTriggerGeometry(0, triangle));
        Assert.HasCount(3, InstanceFieldMap.GetTriggerGeometry(
            documents.Instances.Document.Root.Get("TriggerList").Elements![0]));

        Assert.Throws<ArgumentException>(() => editor.SetTriggerGeometry(0, triangle.Take(2).ToList()));
        Assert.IsFalse(editor.SetTriggerGeometry(7, triangle), "A missing trigger is reported, not thrown.");
    }

    [TestMethod]
    public void WorldPolygonBecomesAPositionAtItsCentreWithOffsetsLikeTheDefaultSquare()
    {
        var placement = TriggerPolygon.FromWorldPolygon(
        [
            new Vector3(10, 10, 2), new Vector3(14, 10, 2), new Vector3(14, 16, 2), new Vector3(10, 16, 2)
        ]);

        Assert.AreEqual(new Vector3(12, 13, 2), placement.Position);
        Assert.AreEqual(new Vector3(-2, -3, 0.025f), placement.LocalPoints[0]);
        Assert.AreEqual(new Vector3(-2, 3, 0.025f), placement.LocalPoints[3]);
        Assert.Throws<ArgumentException>(() => TriggerPolygon.FromWorldPolygon([Vector3.Zero, Vector3.UnitX]));
    }

    private static JsonGffStruct NewTrigger(float x, float y, float z)
    {
        var root = JsonGffField.CreateStruct(0).Struct!;
        root.Add("Tag", JsonGffField.CreateScalar(GffFieldType.CExoString,
            Encoding.UTF8.GetBytes("\"zone\"")));
        var blueprint = new JsonGffDocument("UTT ", root);
        return InstanceFieldMap.CreateInstance(ModuleResourceType.Utt, blueprint, "zone", x, y, z);
    }

    private static AreaDocumentEditSession CreateDocuments()
    {
        JsonGffDocument Document(string type, params string[] lists)
        {
            var root = JsonGffField.CreateStruct(0).Struct!;
            foreach (var list in lists)
                root.Add(list, JsonGffField.CreateList());
            return new JsonGffDocument(type, root);
        }

        return new AreaDocumentEditSession(
            new DocumentSession("area.are", Document("ARE ")),
            new DocumentSession("area.git", Document("GIT ", "TriggerList")),
            new DocumentSession("area.gic", Document("GIC ", "TriggerList")));
    }
}
