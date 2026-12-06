// SPDX-License-Identifier: MIT

using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// Re-applies a blueprint to placed instances as one undoable instance edit. Placement-authored
/// fields (position, heading, trigger geometry, visual transforms, store slot metadata) survive;
/// everything else is rebuilt from the blueprint, as <see cref="BlueprintInstanceSynchronizer"/> does.
/// </summary>
public sealed class AreaBlueprintUpdater
{
    private readonly AreaDocumentEditSession _documents;

    public AreaBlueprintUpdater(AreaDocumentEditSession documents) =>
        _documents = documents ?? throw new ArgumentNullException(nameof(documents));

    /// <summary>
    /// Updates the listed instances of <paramref name="type"/> from <paramref name="blueprint"/>.
    /// Instances that already match are left alone and never open an undo step. Returns the number
    /// changed (0 when nothing needed to change, in which case no history entry exists).
    /// </summary>
    public int UpdateInstances(
        ModuleResourceType type,
        IReadOnlyList<int> indices,
        JsonGffDocument blueprint,
        Func<string, JsonGffDocument?>? loadItemBlueprint = null)
    {
        ArgumentNullException.ThrowIfNull(indices);
        ArgumentNullException.ThrowIfNull(blueprint);
        var listName = BlueprintInstanceSynchronizer.ListFieldName(type);
        var list = _documents.Instances.Document.Root.GetOrNull(listName);
        if (list?.Elements == null)
            return 0;

        var stale = new List<(int Index, string ResRef)>();
        foreach (var index in indices.Distinct().Where(index => index >= 0 && index < list.Elements.Count))
        {
            var instance = list.Elements[index];
            var resRef = InstanceFieldMap.GetTemplateResRef(type, instance);
            if (string.IsNullOrWhiteSpace(resRef) ||
                BlueprintInstanceSynchronizer.IsCurrent(type, blueprint, instance, resRef, loadItemBlueprint))
                continue;
            stale.Add((index, resRef));
        }

        if (stale.Count == 0)
            return 0;

        var description = stale.Count == 1
            ? $"Update {type} instance from blueprint"
            : $"Update {stale.Count} {type} instances from blueprint";
        var changed = _documents.ExecuteInstances(description, () =>
        {
            var live = _documents.Instances.Document.Root.Get(listName);
            // Build every replacement before touching the list so a failure leaves it unchanged.
            var replacements = stale
                .Select(item => (item.Index, Value: BlueprintInstanceSynchronizer.BuildExpected(
                    type, blueprint, live.Elements![item.Index], item.ResRef, loadItemBlueprint)))
                .ToList();
            foreach (var replacement in replacements.OrderByDescending(item => item.Index))
            {
                live.RemoveElementAt(replacement.Index);
                live.InsertElement(replacement.Index, replacement.Value);
            }
        });
        return changed ? stale.Count : 0;
    }

    /// <summary>Updates every instance of <paramref name="type"/> placed from <paramref name="templateResRef"/>.</summary>
    public int UpdateAllWithTemplate(
        ModuleResourceType type,
        string templateResRef,
        JsonGffDocument blueprint,
        Func<string, JsonGffDocument?>? loadItemBlueprint = null) =>
        UpdateInstances(
            type,
            AreaInstanceTemplateQuery.FindByTemplate(_documents.Instances.Document, templateResRef, type)
                .Select(reference => reference.Index)
                .ToArray(),
            blueprint,
            loadItemBlueprint);
}
