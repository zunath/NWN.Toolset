using Nwn.Authoring.Areas.Properties;
using Nwn.Authoring.Behaviors;
using Nwn.Authoring.Fields;
using Nwn.Toolset.Avalonia.Fields;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>
/// Projects the shared native area field catalog into the Properties page's field descriptors and
/// field editors. ResRef, Tileset, Width and Height describe native identity/layout and stay read-only.
/// </summary>
public static class AreaPropertyFieldGroups
{
    /// <summary>The page's groups and fields, labelled from <paramref name="texts"/>.</summary>
    /// <param name="texts">The page's captions.</param>
    /// <param name="choices">Game-data choices for numeric properties.</param>
    /// <param name="policy">Fields the host leaves out or shows read-only.</param>
    /// <param name="includeInstanceDocumentGroups">
    /// Whether groups stored in the instances (GIT) document, such as Audio, are included.
    /// </param>
    public static IReadOnlyList<FieldGroup> Describe(
        AreaPropertiesTexts texts,
        IAreaPropertyChoiceSource? choices = null,
        AreaPropertyFieldPolicy? policy = null,
        bool includeInstanceDocumentGroups = true)
    {
        ArgumentNullException.ThrowIfNull(texts);
        policy ??= AreaPropertyFieldPolicy.Default;

        return AreaPropertyCatalog.Groups
            .Where(group => includeInstanceDocumentGroups || group.Document == AreaPropertyDocumentKind.Area)
            .Select(group => DescribeGroup(group, texts, choices, policy))
            .ToArray();
    }

    /// <summary>
    /// The field editors for the area document behind <paramref name="context"/>, grouped as the
    /// catalog declares. Each group carries its <see cref="AreaPropertyGroupId"/> name as
    /// <see cref="EditorGroup.Id"/>.
    /// </summary>
    /// <param name="context">The area (ARE) document.</param>
    /// <param name="texts">The page's captions.</param>
    /// <param name="choices">Game-data choices for numeric properties.</param>
    /// <param name="policy">Fields the host leaves out or shows read-only.</param>
    /// <param name="scriptSlotHost">Lets script slots browse, open and validate; plain resref text when null.</param>
    /// <param name="instanceContext">
    /// The instances (GIT) document. Groups stored there, such as Audio, are built only when it is supplied.
    /// </param>
    /// <param name="audioPreview">Adds a Play/Stop button to music and ambient sound choices when the host can play them.</param>
    public static IReadOnlyList<EditorGroup> Create(
        EditorFieldContext context,
        AreaPropertiesTexts texts,
        IAreaPropertyChoiceSource? choices = null,
        AreaPropertyFieldPolicy? policy = null,
        IScriptSlotHost? scriptSlotHost = null,
        EditorFieldContext? instanceContext = null,
        IAreaAudioPreview? audioPreview = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(texts);
        policy ??= AreaPropertyFieldPolicy.Default;

        var groups = new List<EditorGroup>();
        foreach (var group in AreaPropertyCatalog.Groups)
        {
            var fieldContext = group.Document == AreaPropertyDocumentKind.Instances ? instanceContext : context;
            if (fieldContext == null)
                continue;

            var fields = group.Fields
                .Where(field => !policy.Excluded.Contains(field.Id))
                .Select(field => CreateField(
                    field, Describe(field, texts, choices, policy), fieldContext, texts, choices,
                    scriptSlotHost, audioPreview))
                .ToArray();
            groups.Add(new EditorGroup(texts.GroupTitle(group.Id), fields) { Id = group.Id.ToString() });
        }

        return groups;
    }

    /// <summary>The choices of a dropdown field built by <see cref="Describe(AreaPropertiesTexts, IAreaPropertyChoiceSource?, AreaPropertyFieldPolicy?, bool)"/>.</summary>
    public static IReadOnlyList<LookupOption> OptionsFor(string? lookupKey, IAreaPropertyChoiceSource? choices) =>
        choices != null && Enum.TryParse<AreaPropertyFieldId>(lookupKey, out var id)
            ? choices.ChoicesFor(id) ?? Array.Empty<LookupOption>()
            : Array.Empty<LookupOption>();

    private static FieldGroup DescribeGroup(
        AreaPropertyGroup group,
        AreaPropertiesTexts texts,
        IAreaPropertyChoiceSource? choices,
        AreaPropertyFieldPolicy policy) => new()
    {
        Title = texts.GroupTitle(group.Id),
        Id = group.Id.ToString(),
        Fields = group.Fields
            .Where(field => !policy.Excluded.Contains(field.Id))
            .Select(field => Describe(field, texts, choices, policy))
            .ToArray(),
    };

    private static FieldViewModel CreateField(
        AreaPropertyField field,
        FieldDescriptor descriptor,
        EditorFieldContext context,
        AreaPropertiesTexts texts,
        IAreaPropertyChoiceSource? choices,
        IScriptSlotHost? scriptSlotHost,
        IAreaAudioPreview? audioPreview)
    {
        if (field.HasAudioPreview && audioPreview != null && descriptor.Kind == EditorKind.TwoDaDropdown)
        {
            return new AudioPreviewDropdownFieldViewModel(
                descriptor, context, OptionsFor(descriptor.LookupKey, choices), field.Id, audioPreview, texts);
        }

        return FieldViewModelFactory.Create(
            descriptor, context, key => OptionsFor(key, choices), scriptSlotHost);
    }

    private static FieldDescriptor Describe(
        AreaPropertyField field,
        AreaPropertiesTexts texts,
        IAreaPropertyChoiceSource? choices,
        AreaPropertyFieldPolicy policy)
    {
        var hasChoices = field.Kind == BehaviorFieldKind.Integer
            && field.BitMask == 0 && field.FixedChoices == null && field.Minimum == null
            && choices?.ChoicesFor(field.Id) != null;
        var kind = field.BitMask != 0 ? EditorKind.BitToggle
            : field.FixedChoices != null ? EditorKind.FixedChoices
            : field.Minimum != null || field.Maximum != null ? EditorKind.Slider
            : field.IsScript ? EditorKind.ScriptSlot
            : hasChoices ? EditorKind.TwoDaDropdown
            : field.IsColor ? EditorKind.Color
            : EditorKindFor(field.Kind);
        return new FieldDescriptor
        {
            Label = texts.FieldLabel(field.Id),
            FieldName = field.NativeName,
            Kind = kind,
            LookupKey = hasChoices ? field.Id.ToString() : null,
            // Every area stores these, and the field type's unset sentinel (255 for a sky box) is
            // not a row of any table, so a dropdown offers only the host's real choices.
            IsRequired = hasChoices || field.FixedChoices != null,
            FieldType = field.FieldType,
            IsReadOnly = field.IsReadOnly || policy.ReadOnly.Contains(field.Id),
            IsMultiline = field.IsMultiline,
            Description = texts.FieldDescription(field.Id),
            ParentStruct = field.ParentStruct,
            ParentStructId = field.ParentStructId,
            BitMask = field.BitMask,
            OffLabel = texts.ToggleOffLabel(field.Id),
            OnLabel = texts.ToggleOnLabel(field.Id),
            Minimum = field.Minimum,
            Maximum = field.Maximum,
            Suffix = field.Suffix,
            Choices = field.FixedChoices?
                .Select(value => new FieldChoice(value, texts.FixedChoiceLabel(field.Id, value)))
                .ToArray(),
        };
    }

    private static EditorKind EditorKindFor(BehaviorFieldKind kind) => kind switch
    {
        BehaviorFieldKind.LocalizedText => EditorKind.LocString,
        BehaviorFieldKind.Text => EditorKind.Text,
        BehaviorFieldKind.Integer => EditorKind.Integer,
        BehaviorFieldKind.Float => EditorKind.Float,
        BehaviorFieldKind.Check => EditorKind.Check,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
