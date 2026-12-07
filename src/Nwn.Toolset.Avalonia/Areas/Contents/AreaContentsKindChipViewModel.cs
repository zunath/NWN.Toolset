using CommunityToolkit.Mvvm.ComponentModel;
using Nwn.Authoring.Resources;
namespace Nwn.Toolset.Avalonia.Areas.Contents;

/// <summary>One filter chip above the contents list: a kind of object, or "All" when <see cref="ResourceType"/> is null.</summary>
public sealed partial class AreaContentsKindChipViewModel : ObservableObject
{
    public AreaContentsKindChipViewModel(
        ModuleResourceType? resourceType, string label, int count, string filterTooltip, string eyeTooltip)
    {
        ResourceType = resourceType;
        Label = label;
        Count = count;
        FilterTooltip = filterTooltip;
        _eyeTooltip = eyeTooltip;
    }

    public ModuleResourceType? ResourceType { get; }
    public string Label { get; }
    public int Count { get; }
    public string FilterTooltip { get; }
    public bool HasEye => ResourceType != null;
    public string Text => ResourceType == null ? Label : $"{Label} {Count}";

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EyeGlyph))]
    private bool _isHidden;

    [ObservableProperty]
    private string _eyeTooltip;

    /// <summary>An open eye while the kind is shown in the map, a struck-through one while hidden.</summary>
    public string EyeGlyph => IsHidden ? "◌" : "◉";
}
