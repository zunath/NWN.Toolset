using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nwn.Toolset.Avalonia.Fields;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>
/// One area-settings group drawn as a card in the inspector's Area tab, with its own collapsed state
/// so a builder can fold away what they never touch.
/// </summary>
public sealed partial class AreaSettingsCardViewModel : ObservableObject
{
    public AreaSettingsCardViewModel(EditorGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        Group = group;
    }

    /// <summary>The group's fields.</summary>
    public EditorGroup Group { get; }

    public string Title => Group.Title;

    /// <summary>The group's stable id ("Lighting"), for a host that adds to one card.</summary>
    public string? Id => Group.Id;

    /// <summary>Whether the card shows its fields.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Chevron))]
    private bool _isExpanded = true;

    /// <summary>
    /// Host content drawn at the top of the card body, above the fields - a preview toggle beside the
    /// lighting fields, say. Null for none.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExtra))]
    private object? _extra;

    public bool HasExtra => Extra != null;

    public string Chevron => IsExpanded ? "▾" : "▸";

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}
