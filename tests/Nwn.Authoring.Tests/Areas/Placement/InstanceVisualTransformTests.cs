using System.Text;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Tests.Areas.Placement;

[TestClass]
public sealed class InstanceVisualTransformTests
{
    private const string Plain =
        """{"__data_type":"GIT ","Placeable List":{"type":"list","value":[{"__struct_id":9,"Bearing":{"type":"float","value":1.5},"X":{"type":"float","value":1.0}}]}}""";

    private const string PlainWithTransform =
        """{"__data_type":"GIT ","Placeable List":{"type":"list","value":[{"__struct_id":9,"Bearing":{"type":"float","value":1.5},"VisualTransform":{"__struct_id":6,"type":"struct","value":{"__struct_id":6,"ScaleX":{"type":"float","value":2.0},"TranslateZ":{"type":"float","value":3.0}}},"X":{"type":"float","value":1.0}}]}}""";

    private const string Animated =
        """{"__data_type":"GIT ","Placeable List":{"type":"list","value":[{"__struct_id":9,"VisTransformList":{"type":"list","value":[{"__struct_id":6,"ScaleX":{"__struct_id":0,"type":"struct","value":{"__struct_id":0,"LerpType":{"type":"int","value":0},"TimerType":{"type":"int","value":0},"ValueTo":{"type":"float","value":2.0}}}}]},"X":{"type":"float","value":1.0}}]}}""";

    private static JsonGffDocument Parse(string json) => JsonGffDocument.Parse(Encoding.UTF8.GetBytes(json));

    private static JsonGffStruct Instance(JsonGffDocument document) =>
        document.Root.Get("Placeable List").Elements![0];

    [TestMethod]
    public void ReadingAnUntouchedInstanceReportsDefaultsAndChangesNothing()
    {
        var document = Parse(Plain);
        var before = document.ToBytes();

        Assert.IsTrue(InstanceVisualTransform.IsDefault(Instance(document)));
        Assert.AreEqual(InstanceVisualTransformValues.Default, InstanceVisualTransform.Read(Instance(document)));
        CollectionAssert.AreEqual(before, document.ToBytes());
    }

    [TestMethod]
    public void WritingAScaleCreatesTheStructWithOnlyThatComponent()
    {
        var document = Parse(Plain);
        using (EditScope.EnterConstruction())
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.ScaleX, 1.5);

        var transform = Instance(document).Get("VisualTransform").Struct!;
        Assert.AreEqual(1, transform.Entries.Count);
        Assert.AreEqual((float?)1.5f, transform.GetSingleOrNull("ScaleX"));
        Assert.AreEqual(6u, ParseStructId(transform));
        Assert.AreEqual(1.5, InstanceVisualTransform.Read(Instance(document)).ScaleX);
        Assert.AreEqual(1.0, InstanceVisualTransform.Read(Instance(document)).ScaleY);
    }

    [TestMethod]
    public void WritingADefaultToAnUntouchedInstanceCreatesNothing()
    {
        var document = Parse(Plain);
        var before = document.ToBytes();
        using (EditScope.EnterConstruction())
        {
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.ScaleY, 1.0);
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.RotateZ, 0.0);
            InstanceVisualTransform.Set(Instance(document), InstanceVisualTransformValues.Default);
        }

        CollectionAssert.AreEqual(before, document.ToBytes());
    }

    [TestMethod]
    public void UpdatingOneComponentLeavesTheOthersByteForByte()
    {
        var document = Parse(PlainWithTransform);
        using (EditScope.EnterConstruction())
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.RotateZ, 45);

        var transform = Instance(document).Get("VisualTransform").Struct!;
        CollectionAssert.AreEquivalent(
            new[] { "RotateZ", "ScaleX", "TranslateZ" }, transform.Entries.Select(entry => entry.Key).ToArray());
        Assert.AreEqual((float?)2.0f, transform.GetSingleOrNull("ScaleX"));
        Assert.AreEqual((float?)3.0f, transform.GetSingleOrNull("TranslateZ"));
        Assert.AreEqual((float?)45f, transform.GetSingleOrNull("RotateZ"));
    }

    [TestMethod]
    public void ResettingAComponentRemovesItAndTheEmptiedStruct()
    {
        var document = Parse(PlainWithTransform);
        using (EditScope.EnterConstruction())
        {
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.ScaleX, 1.0);
            Assert.IsNotNull(Instance(document).GetOrNull("VisualTransform"));
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.TranslateZ, 0.0);
        }

        Assert.IsNull(Instance(document).GetOrNull("VisualTransform"));
        Assert.IsTrue(InstanceVisualTransform.IsDefault(Instance(document)));
    }

    [TestMethod]
    public void ResetRemovesThePlainStructEntirely()
    {
        var document = Parse(PlainWithTransform);
        using (EditScope.EnterConstruction())
            InstanceVisualTransform.Reset(Instance(document));

        CollectionAssert.AreEqual(Parse(Plain).ToBytes(), document.ToBytes());
    }

    [TestMethod]
    public void SettingTheSameValueIsNotAWriteAndUniformScaleWritesOnlyTheAxesThatChange()
    {
        var document = Parse(PlainWithTransform);
        var before = document.ToBytes();
        using (EditScope.EnterConstruction())
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.ScaleX, 2.0);
        CollectionAssert.AreEqual(before, document.ToBytes());

        using (EditScope.EnterConstruction())
            InstanceVisualTransform.SetUniformScale(Instance(document), 2.0);

        Assert.AreEqual(4, Instance(document).Get("VisualTransform").Struct!.Entries.Count);
    }

    [TestMethod]
    public void UniformScaleWritesAllThreeAxes()
    {
        var document = Parse(Plain);
        using (EditScope.EnterConstruction())
            InstanceVisualTransform.SetUniformScale(Instance(document), 0.5);

        var values = InstanceVisualTransform.Read(Instance(document));
        Assert.AreEqual((0.5, 0.5, 0.5), (values.ScaleX, values.ScaleY, values.ScaleZ));
    }

    [TestMethod]
    public void TheAnimatableFormIsEditedInPlaceAndNeverGainsAPlainStruct()
    {
        var document = Parse(Animated);
        using (EditScope.EnterConstruction())
        {
            InstanceVisualTransform.SetUniformScale(Instance(document), 3.0);
            InstanceVisualTransform.SetComponent(Instance(document), InstanceVisualTransformComponent.RotateX, 10);
        }

        var instance = Instance(document);
        Assert.IsNull(instance.GetOrNull("VisualTransform"));
        var entry = instance.Get("VisTransformList").Elements![0];
        Assert.AreEqual((float?)3.0f, entry.Get("ScaleX").Struct!.GetSingleOrNull("ValueTo"));
        Assert.AreEqual((float?)3.0f, entry.Get("ScaleZ").Struct!.GetSingleOrNull("ValueTo"));
        Assert.AreEqual((float?)10f, entry.Get("RotateX").Struct!.GetSingleOrNull("ValueTo"));
        Assert.AreEqual(3.0, InstanceVisualTransform.Read(instance).ScaleY);

        using (EditScope.EnterConstruction())
            InstanceVisualTransform.Reset(instance);

        Assert.IsTrue(InstanceVisualTransform.IsDefault(instance));
        Assert.IsNotNull(entry.GetOrNull("ScaleX"), "The animatable form keeps its component structs.");
    }

    [TestMethod]
    public void OnlyPlaceablesAndDoorsAreOfferedATransform()
    {
        Assert.IsTrue(InstanceVisualTransform.Supports(ModuleResourceType.Utp));
        Assert.IsTrue(InstanceVisualTransform.Supports(ModuleResourceType.Utd));
        Assert.IsFalse(InstanceVisualTransform.Supports(ModuleResourceType.Utc));
        Assert.IsFalse(InstanceVisualTransform.Supports(ModuleResourceType.Uts));
    }

    private static uint ParseStructId(JsonGffStruct value) =>
        uint.Parse(Encoding.ASCII.GetString(value.RawStructId!));
}
