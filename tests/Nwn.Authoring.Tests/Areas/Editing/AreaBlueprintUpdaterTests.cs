using Nwn.Authoring.Areas.Editing;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using Nwn.Authoring.Resources;
using Nwn.Authoring.Tests.Areas.Placement;

namespace Nwn.Authoring.Tests.Areas.Editing;

[TestClass]
public sealed class AreaBlueprintUpdaterTests
{
    [TestMethod]
    public void UpdateAllWithTemplate_RewritesEveryMatchInOneUndoStepKeepingPlacement()
    {
        var (git, blueprint) = Corpus.Load(ModuleResourceType.Utw, "anchor_roche01", "womprat_spwn");
        using var documents = Session(git);
        var targets = AreaInstanceTemplateQuery.FindByTemplate(git, "womprat_spwn", ModuleResourceType.Utw);
        Assert.IsTrue(targets.Count > 0);
        var before = documents.Instances.ToBytes();
        var positions = targets
            .Select(item => InstanceFieldMap.GetPosition(ModuleResourceType.Utw, Waypoint(git, item.Index))).ToList();
        using (EditScope.EnterConstruction())
            blueprint.Root.SetString("Tag", GffFieldType.CExoString, "RETAGGED_BY_BLUEPRINT");

        var changed = new AreaBlueprintUpdater(documents)
            .UpdateAllWithTemplate(ModuleResourceType.Utw, "womprat_spwn", blueprint);

        Assert.AreEqual(targets.Count, changed);
        for (var i = 0; i < targets.Count; i++)
        {
            var instance = Waypoint(git, targets[i].Index);
            Assert.AreEqual("RETAGGED_BY_BLUEPRINT", InstanceFieldMap.GetTag(instance));
            Assert.AreEqual(positions[i], InstanceFieldMap.GetPosition(ModuleResourceType.Utw, instance));
        }

        Assert.IsTrue(documents.UndoInstances());
        CollectionAssert.AreEqual(before, documents.Instances.ToBytes());
        Assert.IsFalse(documents.CanUndoInstances, "All instances must have been one undo step.");
    }

    [TestMethod]
    public void UpdateInstances_UpdatesOnlyTheListedInstance()
    {
        var (git, blueprint) = Corpus.Load(ModuleResourceType.Utw, "anchor_roche01", "womprat_spwn");
        using var documents = Session(git);
        var targets = AreaInstanceTemplateQuery.FindByTemplate(git, "womprat_spwn", ModuleResourceType.Utw);
        using (EditScope.EnterConstruction())
            blueprint.Root.SetString("Tag", GffFieldType.CExoString, "ONLY_ONE");
        var untouched = InstanceFieldMap.GetTag(Waypoint(git, targets[1].Index));

        Assert.AreEqual(
            1,
            new AreaBlueprintUpdater(documents).UpdateInstances(
                ModuleResourceType.Utw, new[] { targets[0].Index }, blueprint));

        Assert.AreEqual("ONLY_ONE", InstanceFieldMap.GetTag(Waypoint(git, targets[0].Index)));
        Assert.AreEqual(untouched, InstanceFieldMap.GetTag(Waypoint(git, targets[1].Index)));
    }

    [TestMethod]
    public void UpdateInstances_LeavesCurrentInstancesAloneAndOpensNoUndoStep()
    {
        var (git, blueprint) = Corpus.Load(ModuleResourceType.Utw, "anchor_roche01", "womprat_spwn");
        using var documents = Session(git);
        var updater = new AreaBlueprintUpdater(documents);
        updater.UpdateAllWithTemplate(ModuleResourceType.Utw, "womprat_spwn", blueprint);
        var depth = documents.Instances.UndoStack.Position;

        Assert.AreEqual(0, updater.UpdateAllWithTemplate(ModuleResourceType.Utw, "womprat_spwn", blueprint));
        Assert.AreEqual(depth, documents.Instances.UndoStack.Position);
    }

    [TestMethod]
    public void FindByTemplate_SearchesEveryListAndIgnoresCase()
    {
        var root = new JsonGffStruct();
        using (EditScope.EnterConstruction())
        {
            root.Add("Creature List", List(ModuleResourceType.Utc, "shared", "other", "SHARED"));
            root.Add("Placeable List", List(ModuleResourceType.Utp, "shared"));
        }

        var git = new JsonGffDocument("GIT ", root);

        CollectionAssert.AreEqual(
            new[]
            {
                new AreaInstanceReference(ModuleResourceType.Utc, 0),
                new AreaInstanceReference(ModuleResourceType.Utc, 2),
                new AreaInstanceReference(ModuleResourceType.Utp, 0)
            },
            AreaInstanceTemplateQuery.FindByTemplate(git, "Shared").ToArray());
        Assert.AreEqual(1, AreaInstanceTemplateQuery.FindByTemplate(git, "shared", ModuleResourceType.Utp).Count);
        Assert.AreEqual(0, AreaInstanceTemplateQuery.FindByTemplate(git, "missing").Count);
        Assert.AreEqual(0, AreaInstanceTemplateQuery.FindByTemplate(git, " ").Count);
    }

    private static JsonGffField List(ModuleResourceType type, params string[] resRefs)
    {
        var list = JsonGffField.CreateList();
        foreach (var resRef in resRefs)
        {
            var item = JsonGffField.CreateStruct(0).Struct!;
            item.SetString("TemplateResRef", GffFieldType.ResRef, resRef);
            list.InsertElement(list.Elements!.Count, item);
        }

        return list;
    }

    private static JsonGffStruct Waypoint(JsonGffDocument git, int index) =>
        git.Root.GetListOrEmpty("WaypointList")[index];

    private static AreaDocumentEditSession Session(JsonGffDocument git) => new(
        new DocumentSession("a.are", new JsonGffDocument("ARE ", new JsonGffStruct())),
        new DocumentSession("a.git", git),
        new DocumentSession("a.gic", new JsonGffDocument("GIC ", new JsonGffStruct())));
}
