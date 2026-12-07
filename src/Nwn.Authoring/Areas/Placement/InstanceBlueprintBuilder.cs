// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using Nwn.Authoring.Documents.Native;
using Nwn.Authoring.Documents.NimGff;
using Nwn.Authoring.Editing;
using ResourceType = Nwn.Authoring.Resources.ModuleResourceType;

namespace Nwn.Authoring.Areas.Placement
{
    /// <summary>
    /// Builds a blueprint document from a placed instance: the inverse of
    /// <see cref="InstanceFieldMap.CreateInstance"/>. Every field that function adds for a placement
    /// is removed, and everything else is carried over, so placing the new blueprint again
    /// reproduces the instance apart from where it stands.
    /// </summary>
    /// <remarks>
    /// Checked against the module corpus: an instance differs from its blueprint at the top level by
    /// exactly its position, heading, trigger Geometry, sound GeneratedType and the blueprint-only
    /// Comment/PaletteID (Comment/ID for stores). Inventory is the one nested difference: instances
    /// carry each item as a full inline struct, blueprints carry a reference (InventoryRes /
    /// EquippedRes), so those are collapsed back to references.
    /// </remarks>
    public static class InstanceBlueprintBuilder
    {
        private static readonly Regex ResRefPattern = new("^[a-z0-9_]{1,16}$", RegexOptions.Compiled);
        private const int MaxTagLength = 32;

        /// <summary>
        /// Creates the blueprint for <paramref name="type"/> from <paramref name="instance"/> under
        /// <paramref name="newResRef"/>. The instance is not modified.
        /// </summary>
        /// <exception cref="ArgumentException">The resref is not 1-16 lowercase letters, digits or underscores, or the tag is longer than 32 characters.</exception>
        public static BlueprintFromInstanceResult Create(
            ResourceType type,
            JsonGffStruct instance,
            string newResRef,
            BlueprintFromInstanceOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentException.ThrowIfNullOrWhiteSpace(newResRef);
            var resRef = newResRef.Trim().ToLowerInvariant();
            if (!ResRefPattern.IsMatch(resRef))
                throw new ArgumentException(
                    "A resref is 1-16 lowercase letters, digits and underscores.", nameof(newResRef));
            if (options?.Tag is { } requestedTag && requestedTag.Length > MaxTagLength)
                throw new ArgumentException($"A tag is at most {MaxTagLength} characters.", nameof(options));

            var dataType = DataType(type);
            var placementFields = PlacementFields(type);
            var dropped = new List<string>();
            var templateField = InstanceFieldMap.GetInstanceTemplateField(type);

            // Detached construction, not an edit to any open document's undo stack.
            using var construction = EditScope.EnterConstruction();
            var root = new JsonGffStruct();

            foreach (var (name, field) in instance.Entries)
            {
                if (placementFields.Contains(name))
                {
                    dropped.Add(name);
                    continue;
                }

                if (name == templateField)
                    continue;

                if (name is "ItemList" or "Equip_ItemList" && field.Elements != null)
                {
                    root.Add(name, CollapseItems(name, field, dropped));
                    continue;
                }

                if (type == ResourceType.Utm && name == "StoreList" && field.Elements != null)
                {
                    root.Add(name, CollapseStorePanes(field, dropped));
                    continue;
                }

                root.Add(name, InstanceFieldMap.CloneField(field));
            }

            root.SetString(templateField, GffFieldType.ResRef, resRef);

            var tag = options?.Tag ?? InstanceFieldMap.GetTag(instance);
            if (string.IsNullOrEmpty(tag))
                tag = resRef;
            if (tag.Length > MaxTagLength)
            {
                dropped.Add($"Tag (truncated to {MaxTagLength} characters)");
                tag = tag[..MaxTagLength];
            }

            InstanceFieldMap.SetTag(root, tag);

            if (options?.PaletteId is { } palette)
                root.SetInt(type == ResourceType.Utm ? "ID" : "PaletteID", GffFieldType.Byte, palette);
            if (options?.Comment is { } comment)
                root.SetString("Comment", GffFieldType.CExoString, comment);

            return new BlueprintFromInstanceResult(new JsonGffDocument(dataType, root), dropped);
        }

        /// <summary>The root "__data_type" a blueprint of this type carries, with its trailing space.</summary>
        public static string DataType(ResourceType type) => type switch
        {
            ResourceType.Utc => "UTC ",
            ResourceType.Utd => "UTD ",
            ResourceType.Uti => "UTI ",
            ResourceType.Utp => "UTP ",
            ResourceType.Uts => "UTS ",
            ResourceType.Utm => "UTM ",
            ResourceType.Utt => "UTT ",
            ResourceType.Utw => "UTW ",
            _ => throw new ArgumentOutOfRangeException(
                nameof(type), type, $"{type} does not have placed instances.")
        };

        /// <summary>
        /// The fields a placement adds on top of its blueprint. The first group is exactly what
        /// <see cref="InstanceFieldMap.CreateInstance"/> stamps; the transforms are what
        /// <see cref="BlueprintInstanceSynchronizer"/> preserves as placement-authored.
        /// </summary>
        private static HashSet<string> PlacementFields(ResourceType type)
        {
            var fields = type switch
            {
                ResourceType.Utd or ResourceType.Utp => new HashSet<string> { "X", "Y", "Z", "Bearing" },
                ResourceType.Uts => new HashSet<string>
                    { "XPosition", "YPosition", "ZPosition", "GeneratedType" },
                ResourceType.Utt => new HashSet<string>
                {
                    "XPosition", "YPosition", "ZPosition", "XOrientation", "YOrientation",
                    "ZOrientation", "Geometry"
                },
                ResourceType.Utc or ResourceType.Utw or ResourceType.Utm or ResourceType.Uti => new HashSet<string>
                    { "XPosition", "YPosition", "ZPosition", "XOrientation", "YOrientation" },
                _ => throw new ArgumentOutOfRangeException(
                    nameof(type), type, $"{type} does not have placed instances.")
            };

            if (type != ResourceType.Utm)
            {
                fields.Add("VisualTransform");
                fields.Add("VisTransformList");
            }

            return fields;
        }

        /// <summary>
        /// Turns inline item structs back into the slot a blueprint stores: a reference by resref plus
        /// the slot metadata the instance kept. Slots that already are references are cloned untouched.
        /// </summary>
        private static JsonGffField CollapseItems(string listName, JsonGffField list, List<string> dropped)
        {
            var referenceField = listName == "Equip_ItemList" ? "EquippedRes" : "InventoryRes";
            var result = JsonGffField.CreateList();
            var collapsed = 0;
            foreach (var slot in list.Elements!)
            {
                var copy = IsInline(slot)
                    ? Reference(slot, referenceField)
                    : InstanceFieldMap.Duplicate(slot);
                if (IsInline(slot))
                    collapsed++;
                result.InsertElement(result.Elements!.Count, copy);
            }

            if (collapsed > 0)
                dropped.Add($"{listName} ({collapsed} inline item(s) collapsed to blueprint references)");
            return result;
        }

        private static JsonGffField CollapseStorePanes(JsonGffField panes, List<string> dropped)
        {
            var result = JsonGffField.CreateList();
            foreach (var pane in panes.Elements!)
            {
                var copy = JsonGffField.CreateStruct(pane.StructId ?? 0).Struct!;
                foreach (var (name, field) in pane.Entries)
                {
                    copy.Add(
                        name,
                        name == "ItemList" && field.Elements != null
                            ? CollapseItems(name, field, dropped)
                            : InstanceFieldMap.CloneField(field));
                }

                result.InsertElement(result.Elements!.Count, copy);
            }

            return result;
        }

        private static bool IsInline(JsonGffStruct slot) =>
            slot.Contains("TemplateResRef") && !slot.Contains("InventoryRes") && !slot.Contains("EquippedRes");

        private static JsonGffStruct Reference(JsonGffStruct inline, string referenceField)
        {
            var slot = JsonGffField.CreateStruct(inline.StructId ?? 0).Struct!;
            foreach (var keep in new[] { "Dropable", "Infinite", "Pickpocketable", "Repos_PosX", "Repos_Posy" })
            {
                if (inline.GetOrNull(keep) is { } field)
                    slot.Add(keep, InstanceFieldMap.CloneField(field));
            }

            slot.SetString(referenceField, GffFieldType.ResRef, inline.GetStringOrNull("TemplateResRef") ?? string.Empty);
            return slot;
        }
    }
}
