// SPDX-License-Identifier: MIT

using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>Finds placed instances by the blueprint they were placed from.</summary>
public static class AreaInstanceTemplateQuery
{
    private static readonly ModuleResourceType[] PlacedTypes =
    {
        ModuleResourceType.Utc, ModuleResourceType.Utd, ModuleResourceType.Uti, ModuleResourceType.Utp,
        ModuleResourceType.Uts, ModuleResourceType.Utm, ModuleResourceType.Utt, ModuleResourceType.Utw
    };

    /// <summary>
    /// Every instance in <paramref name="git"/> whose blueprint resref is <paramref name="templateResRef"/>
    /// (case-insensitive), across all instance lists, or only <paramref name="type"/>'s list when given.
    /// This is the "select all of this blueprint" answer; the same resref can exist in two lists
    /// (a creature and a placeable may share one), so the type matters when the caller knows it.
    /// </summary>
    public static IReadOnlyList<AreaInstanceReference> FindByTemplate(
        JsonGffDocument git, string templateResRef, ModuleResourceType? type = null)
    {
        ArgumentNullException.ThrowIfNull(git);
        if (string.IsNullOrWhiteSpace(templateResRef))
            return Array.Empty<AreaInstanceReference>();

        var found = new List<AreaInstanceReference>();
        foreach (var candidate in type is { } only ? new[] { only } : PlacedTypes)
        {
            var list = git.Root.GetOrNull(BlueprintInstanceSynchronizer.ListFieldName(candidate));
            if (list?.Elements == null)
                continue;
            for (var index = 0; index < list.Elements.Count; index++)
            {
                if (string.Equals(
                        InstanceFieldMap.GetTemplateResRef(candidate, list.Elements[index]),
                        templateResRef,
                        StringComparison.OrdinalIgnoreCase))
                    found.Add(new AreaInstanceReference(candidate, index));
            }
        }

        return found;
    }
}
