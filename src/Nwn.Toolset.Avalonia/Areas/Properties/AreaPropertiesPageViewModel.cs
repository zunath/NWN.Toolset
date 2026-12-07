using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Nwn.Authoring.Fields;
using Nwn.Authoring.Resources;
using Nwn.Toolset.Avalonia.Fields;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>
/// The area document's Properties page: the native area property groups above one expandable
/// section per placed-instance list. Each <see cref="EditorGroup"/> carries a stable
/// <see cref="EditorGroup.Id"/> (the <c>AreaPropertyGroupId</c> name) for hosts that lay groups out themselves.
/// </summary>
/// <remarks>
/// The page owns presentation state that belongs to the open document rather than its transient
/// view - which cards are expanded - so switching document tabs returns the builder to the page as
/// they left it. Document history, saving and scene selection stay with the host.
/// </remarks>
public partial class AreaPropertiesPageViewModel : ObservableObject
{
    private readonly IAreaPropertyChoiceSource? _choices;

    /// <summary>The page's captions.</summary>
    public AreaPropertiesTexts Texts { get; }

    public ObservableCollection<EditorGroup> AreaPropertyGroups { get; } = new();

    public ObservableCollection<AreaInstanceSectionViewModel> Sections { get; } = new();

    /// <summary>
    /// <see cref="AreaPropertyGroups"/> as inspector cards, in the same order, each remembering
    /// whether it is folded for as long as the document is open.
    /// </summary>
    public IReadOnlyList<AreaSettingsCardViewModel> Cards { get; }

    /// <summary>The card of the group with stable id <paramref name="groupId"/>, if the page has one.</summary>
    public AreaSettingsCardViewModel? CardFor(string groupId) =>
        Cards.FirstOrDefault(card => string.Equals(card.Id, groupId, StringComparison.Ordinal));

    /// <summary>Unfolds every card.</summary>
    public void ExpandAllCards()
    {
        foreach (var card in Cards)
            card.IsExpanded = true;
    }

    /// <summary>Folds every card.</summary>
    public void CollapseAllCards()
    {
        foreach (var card in Cards)
            card.IsExpanded = false;
    }

    /// <summary>Whether the top-level Area Properties card is expanded in this open document.</summary>
    [ObservableProperty]
    private bool _areaPropertiesExpanded;

    public string AreaPropertiesHeader => Texts.Get(AreaPropertiesStringId.AreaPropertiesHeader);

    /// <param name="areaContext">The area (ARE) document and the host transaction its fields edit through.</param>
    /// <param name="texts">The page's captions; English when omitted.</param>
    /// <param name="choices">Game-data choices for numeric area properties; plain numbers when null.</param>
    /// <param name="policy">Fields the host leaves out or shows read-only.</param>
    /// <param name="scriptSlotHost">Lets the area script slots browse, open and validate; plain text when null.</param>
    /// <param name="instanceContext">
    /// The instances (GIT) document and its transaction. The Audio group lives there and is built only
    /// when this is supplied.
    /// </param>
    /// <param name="audioPreview">Adds Play/Stop to music and ambient sound fields when supplied.</param>
    public AreaPropertiesPageViewModel(
        EditorFieldContext areaContext,
        AreaPropertiesTexts? texts = null,
        IAreaPropertyChoiceSource? choices = null,
        AreaPropertyFieldPolicy? policy = null,
        IScriptSlotHost? scriptSlotHost = null,
        EditorFieldContext? instanceContext = null,
        IAreaAudioPreview? audioPreview = null)
    {
        ArgumentNullException.ThrowIfNull(areaContext);
        Texts = texts ?? AreaPropertiesTexts.English;
        _choices = choices;
        foreach (var group in AreaPropertyFieldGroups.Create(
                     areaContext, Texts, choices, policy, scriptSlotHost, instanceContext, audioPreview))
            AreaPropertyGroups.Add(group);
        Cards = AreaPropertyGroups.Select(group => new AreaSettingsCardViewModel(group)).ToArray();
    }

    /// <summary>The section caption for one catalog entry.</summary>
    public string SectionTitle(AreaInstanceSectionDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return Texts.Get(definition.Title);
    }

    /// <summary>The section listing <paramref name="type"/>, if the page has one.</summary>
    public AreaInstanceSectionViewModel? SectionFor(ModuleResourceType type) =>
        Sections.FirstOrDefault(section => section.BlueprintType == type);

    /// <summary>
    /// Writes any slider value still waiting for its pause, so a save or an undo straight after a
    /// drag keeps what the builder set.
    /// </summary>
    public void CommitPendingEdits()
    {
        foreach (var slider in AreaPropertyGroups.SelectMany(group => group.Fields).OfType<SliderFieldViewModel>())
            slider.CommitPending();
    }

    /// <summary>Reloads every area property field after undo, redo or an external reload.</summary>
    public void RefreshAreaPropertyFields()
    {
        foreach (var group in AreaPropertyGroups)
        foreach (var field in group.Fields)
            field.RefreshFromDocument();
    }

    /// <summary>Rebuilds every section's rows after an instance-list change.</summary>
    public void RefreshInstanceSections()
    {
        foreach (var section in Sections)
            section.RefreshFromDocument();
    }

    /// <summary>Re-resolves TLK-backed labels and choices after the host's tables change.</summary>
    public void RefreshTlkLabels()
    {
        var fields = AreaPropertyGroups.SelectMany(group => group.Fields).ToArray();
        foreach (var field in fields.OfType<LocStringFieldViewModel>())
            field.RefreshFromDocument();
        foreach (var field in fields.OfType<DropdownFieldViewModel>()
                     .Where(field => field.Descriptor.Kind == EditorKind.TwoDaDropdown))
            field.RefreshOptions(AreaPropertyFieldGroups.OptionsFor(field.Descriptor.LookupKey, _choices));
        foreach (var section in Sections)
            section.RefreshTlkLabels();
    }

    /// <summary>Applies every section's save-time normalization; false refuses the save.</summary>
    public bool PrepareForSave()
    {
        foreach (var section in Sections)
        {
            if (!section.PrepareForSave())
                return false;
        }

        return true;
    }
}
