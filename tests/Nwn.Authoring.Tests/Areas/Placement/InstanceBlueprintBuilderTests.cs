using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Tests.Areas.Placement;

[TestClass]
public sealed class InstanceBlueprintBuilderTests
{
    // One real placement per list, each with its source blueprint in the Module corpus.
    [TestMethod]
    [DataRow(ModuleResourceType.Utc, "hiddenquestzone", "sithbasementgive")]
    [DataRow(ModuleResourceType.Utd, "house_int_1", "_mdrn_dt_wood")]
    [DataRow(ModuleResourceType.Utp, "vrotrnsrooftops2", "_mdrn_pl_df_ss5")]
    [DataRow(ModuleResourceType.Uts, "tat_anc_droidshp", "night_metalsound")]
    [DataRow(ModuleResourceType.Utt, "korr_ravine", "anti_spawn_trigg")]
    [DataRow(ModuleResourceType.Utw, "kashyyykpaths", "wp_stuck")]
    [DataRow(ModuleResourceType.Utm, "druz_wpnarm", "druz_wpnarm")]
    public void Create_RebuildsTheSourceBlueprintFromARealPlacement(
        ModuleResourceType type, string area, string resRef)
    {
        var (git, blueprint) = Corpus.Load(type, area, resRef);
        var instance = Corpus.FindInstance(git, type, resRef);

        var result = InstanceBlueprintBuilder.Create(
            type, instance, resRef, new BlueprintFromInstanceOptions(Tag: blueprint.Root.GetStringOrNull("Tag")));

        // The blueprint-only bookkeeping (palette/comment) is not on an instance, so compare without it.
        using (Nwn.Authoring.Editing.EditScope.EnterConstruction())
        {
            blueprint.Root.Remove("Comment");
            blueprint.Root.Remove(type == ModuleResourceType.Utm ? "ID" : "PaletteID");
        }

        Assert.AreEqual(blueprint.DataType, result.Document.DataType);
        Assert.IsTrue(
            StoreInstanceSynchronizer.Equivalent(blueprint.Root, result.Document.Root),
            "The built blueprint differs from the corpus blueprint.");
        Assert.IsTrue(result.Dropped.Count > 0);
    }

    [TestMethod]
    public void Create_RoundTripsThroughCreateInstanceToTheSamePlacement()
    {
        var (git, _) = Corpus.Load(ModuleResourceType.Utp, "vrotrnsrooftops2", "_mdrn_pl_df_ss5");
        var instance = Corpus.FindInstance(git, ModuleResourceType.Utp, "_mdrn_pl_df_ss5");
        var (x, y, z) = InstanceFieldMap.GetPosition(ModuleResourceType.Utp, instance);
        var (ox, oy) = InstanceFieldMap.GetOrientation(ModuleResourceType.Utp, instance);

        var blueprint = InstanceBlueprintBuilder.Create(ModuleResourceType.Utp, instance, "new_rug").Document;
        var replaced = InstanceFieldMap.CreateInstance(ModuleResourceType.Utp, blueprint, "new_rug", x, y, z, ox, oy);

        Assert.AreEqual("new_rug", InstanceFieldMap.GetTemplateResRef(ModuleResourceType.Utp, replaced));
        Assert.AreEqual(blueprint.Root.GetStringOrNull("Tag"), InstanceFieldMap.GetTag(replaced));
        Assert.IsFalse(blueprint.Root.Contains("Bearing"));
        Assert.IsFalse(blueprint.Root.Contains("X"));
    }

    [TestMethod]
    public void Create_DropsTriggerGeometryAndTransforms()
    {
        var (git, _) = Corpus.Load(ModuleResourceType.Utt, "korr_ravine", "anti_spawn_trigg");
        var instance = Corpus.FindInstance(git, ModuleResourceType.Utt, "anti_spawn_trigg");
        Assert.IsTrue(instance.Contains("Geometry"));

        var result = InstanceBlueprintBuilder.Create(ModuleResourceType.Utt, instance, "anti_spawn_2");

        Assert.IsFalse(result.Document.Root.Contains("Geometry"));
        CollectionAssert.IsSubsetOf(new[] { "Geometry", "XPosition", "ZOrientation" }, result.Dropped.ToArray());
        Assert.IsTrue(instance.Contains("Geometry"), "The source instance must not be modified.");
    }

    [TestMethod]
    public void Create_CollapsesInlineInventoryToBlueprintReferences()
    {
        var (git, _) = Corpus.Load(ModuleResourceType.Utm, "druz_wpnarm", "druz_wpnarm");
        var instance = Corpus.FindInstance(git, ModuleResourceType.Utm, "druz_wpnarm");

        var result = InstanceBlueprintBuilder.Create(ModuleResourceType.Utm, instance, "druz_copy");

        var slot = result.Document.Root.GetListOrEmpty("StoreList")[0].GetOrNull("ItemList")!.Elements![0];
        Assert.IsTrue(slot.Contains("InventoryRes"));
        Assert.IsFalse(slot.Contains("TemplateResRef"));
        Assert.IsTrue(result.Dropped.Any(note => note.Contains("collapsed")));
        Assert.AreEqual("druz_copy", result.Document.Root.GetStringOrNull("ResRef"));
    }

    [TestMethod]
    public void Create_AppliesTagAndPaletteRules()
    {
        var (git, _) = Corpus.Load(ModuleResourceType.Utw, "kashyyykpaths", "wp_stuck");
        var instance = Corpus.FindInstance(git, ModuleResourceType.Utw, "wp_stuck");

        var keep = InstanceBlueprintBuilder.Create(ModuleResourceType.Utw, instance, "  WP_New ");
        Assert.AreEqual("wp_new", keep.Document.Root.GetStringOrNull("TemplateResRef"));
        Assert.AreEqual(InstanceFieldMap.GetTag(instance), keep.Document.Root.GetStringOrNull("Tag"));
        Assert.IsFalse(keep.Document.Root.Contains("PaletteID"));

        var custom = InstanceBlueprintBuilder.Create(
            ModuleResourceType.Utw, instance, "wp_new", new BlueprintFromInstanceOptions("MY_TAG", 7, "from map"));
        Assert.AreEqual("MY_TAG", custom.Document.Root.GetStringOrNull("Tag"));
        Assert.AreEqual(7, custom.Document.Root.GetIntOrNull("PaletteID"));
        Assert.AreEqual("from map", custom.Document.Root.GetStringOrNull("Comment"));
    }

    [TestMethod]
    public void Create_FallsBackToTheResRefWhenTheInstanceHasNoTag()
    {
        var instance = JsonGffField.CreateStruct(5).Struct!;
        instance.SetString("TemplateResRef", GffFieldType.ResRef, "old");
        instance.SetSingle("XPosition", 1f);

        var result = InstanceBlueprintBuilder.Create(ModuleResourceType.Utw, instance, "fresh");

        Assert.AreEqual("fresh", result.Document.Root.GetStringOrNull("Tag"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("way_too_long_for_a_resref")]
    [DataRow("has space")]
    [DataRow("Bad-Dash")]
    public void Create_RejectsInvalidResRefs(string resRef)
    {
        var instance = JsonGffField.CreateStruct(5).Struct!;
        Assert.ThrowsExactly<ArgumentException>(
            () => InstanceBlueprintBuilder.Create(ModuleResourceType.Utw, instance, resRef));
    }

    [TestMethod]
    public void Create_RejectsTypesWithoutPlacements()
    {
        var instance = JsonGffField.CreateStruct(0).Struct!;
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => InstanceBlueprintBuilder.Create(ModuleResourceType.Nss, instance, "x"));
    }
}
