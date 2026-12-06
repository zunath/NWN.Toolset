using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Tests.Areas.Placement;

/// <summary>Reads real module files from SWLOR_TEST_REPOSITORY_ROOT (read-only); the test is inconclusive without it.</summary>
internal static class Corpus
{
    public static (JsonGffDocument Git, JsonGffDocument Blueprint) Load(ModuleResourceType type, string area, string resRef)
    {
        var root = Environment.GetEnvironmentVariable("SWLOR_TEST_REPOSITORY_ROOT");
        if (string.IsNullOrWhiteSpace(root))
            Assert.Inconclusive("Set SWLOR_TEST_REPOSITORY_ROOT to the SWLOR repository to run corpus tests.");
        var module = Path.Combine(root, "Module");
        var extension = type.ToString().ToLowerInvariant();
        return (
            JsonGffDocument.Load(Path.Combine(module, "git", area + ".git.json")),
            JsonGffDocument.Load(Path.Combine(module, extension, resRef + "." + extension + ".json")));
    }

    public static JsonGffStruct FindInstance(JsonGffDocument git, ModuleResourceType type, string resRef) =>
        git.Root.GetListOrEmpty(BlueprintInstanceSynchronizer.ListFieldName(type))
            .First(item => string.Equals(
                InstanceFieldMap.GetTemplateResRef(type, item), resRef, StringComparison.OrdinalIgnoreCase));

}
