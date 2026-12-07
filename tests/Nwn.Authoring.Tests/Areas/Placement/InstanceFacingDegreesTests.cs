using System.Text;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Tests.Areas.Placement;

[TestClass]
public sealed class InstanceFacingDegreesTests
{
    private static JsonGffStruct Instance(string json) =>
        JsonGffDocument.Parse(Encoding.UTF8.GetBytes(
            "{\"__data_type\":\"GIT \",\"List\":{\"type\":\"list\",\"value\":[" + json + "]}}"))
            .Root.Get("List").Elements![0];

    [TestMethod]
    public void BearingKindsReadTheStoredAngleInDegreesAndWrapIt()
    {
        var instance = Instance("""{"__struct_id":9,"Bearing":{"type":"float","value":-1.5707964}}""");

        Assert.AreEqual(270.0, InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Utp, instance), 1e-4);
    }

    [TestMethod]
    public void OrientationKindsReadTheVectorAngle()
    {
        var instance = Instance(
            """{"__struct_id":4,"XOrientation":{"type":"float","value":0.0},"YOrientation":{"type":"float","value":1.0}}""");

        Assert.AreEqual(90.0, InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Utc, instance), 1e-9);
    }

    [TestMethod]
    public void ReadingNeverChangesWhatIsStored()
    {
        var instance = Instance("""{"__struct_id":9,"Bearing":{"type":"float","value":2.5}}""");
        var before = instance.GetSingleOrNull("Bearing");

        InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Utd, instance);
        InstanceFieldMap.GetOrientation(ModuleResourceType.Utd, instance);

        Assert.AreEqual((float?)before, instance.GetSingleOrNull("Bearing"));
    }

    [TestMethod]
    public void BearingRoundTripsThroughDegreesWithinFloatPrecisionAndStaysInMinusPiToPi()
    {
        foreach (var degrees in new[] { 0.0, 1.0, 45.0, 90.0, 179.9, 180.0, 181.0, 270.0, 359.9 })
        {
            var instance = Instance("""{"__struct_id":9,"Bearing":{"type":"float","value":0.0}}""");
            using (EditScope.EnterConstruction())
                InstanceFieldMap.SetFacingDegrees(ModuleResourceType.Utp, instance, degrees);

            var bearing = instance.GetSingleOrNull("Bearing");
            Assert.IsTrue(bearing is > -MathF.PI - 1e-6f and <= MathF.PI + 1e-6f, $"{degrees} stored {bearing}");
            Assert.AreEqual(degrees, InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Utp, instance), 1e-4, $"{degrees}");
        }
    }

    [TestMethod]
    public void OrientationRoundTripsAndAxisAnglesStoreCleanZeros()
    {
        var instance = Instance(
            """{"__struct_id":4,"XOrientation":{"type":"float","value":1.0},"YOrientation":{"type":"float","value":0.0}}""");
        using (EditScope.EnterConstruction())
            InstanceFieldMap.SetFacingDegrees(ModuleResourceType.Utc, instance, 90);

        Assert.AreEqual((float?)0f, instance.GetSingleOrNull("XOrientation"));
        Assert.AreEqual((float?)1f, instance.GetSingleOrNull("YOrientation"));

        foreach (var degrees in new[] { 0.0, 33.3, 180.0, 359.9 })
        {
            using (EditScope.EnterConstruction())
                InstanceFieldMap.SetFacingDegrees(ModuleResourceType.Utt, instance, degrees);
            Assert.AreEqual(degrees, InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Utt, instance), 1e-3);
        }
    }

    [TestMethod]
    public void AnyAngleWraps()
    {
        Assert.AreEqual(40.0, InstanceFieldMap.WrapDegrees(400), 1e-9);
        Assert.AreEqual(350.0, InstanceFieldMap.WrapDegrees(-10), 1e-9);
        Assert.AreEqual(0.0, InstanceFieldMap.WrapDegrees(360), 1e-9);
        Assert.AreEqual(0.0, InstanceFieldMap.WrapDegrees(-1e-20));
    }

    [TestMethod]
    public void SoundsHaveNoHeadingToRead()
    {
        var instance = Instance("""{"__struct_id":6,"XPosition":{"type":"float","value":0.0}}""");

        Assert.AreEqual(0.0, InstanceFieldMap.GetFacingDegrees(ModuleResourceType.Uts, instance));
    }
}
