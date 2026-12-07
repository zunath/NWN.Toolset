// SPDX-License-Identifier: MIT

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Data;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Nwn.Toolset.Avalonia.Localization;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>The area selection menu, with selection state and actions supplied by the host.</summary>
public sealed class AreaSelectionContextMenu : ContextMenu
{
    // Themes are keyed by type: without this the subclass finds no ContextMenu template and opens at zero size.
    protected override Type StyleKeyOverride => typeof(ContextMenu);

    public AreaSelectionContextMenu(IAreaSelectionContextMenuState state, AreaSelectionTexts? texts = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        texts ??= AreaSelectionTexts.English;
        DataContext = state;

        var name = new MenuItem { IsEnabled = false };
        name.Bind(MenuItem.HeaderProperty, new Binding(nameof(IAreaSelectionContextMenuState.SelectionName)));
        var glyph = new TextBlock
        {
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center
        };
        glyph.Bind(TextBlock.TextProperty, new Binding(nameof(IAreaSelectionContextMenuState.SelectionGlyph)));
        glyph.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension("AccentBrush"));
        name.Icon = glyph;

        var kind = new MenuItem { IsEnabled = false };
        kind.Bind(MenuItem.HeaderProperty, new Binding(nameof(IAreaSelectionContextMenuState.SelectionKindLabel)));
        kind.Bind(ToolTip.TipProperty, new Binding(nameof(IAreaSelectionContextMenuState.SelectionResRef)));

        Items.Add(name);
        Items.Add(kind);
        Items.Add(new Separator());
        Items.Add(CreateAction(texts.Get(AreaSelectionStringId.OpenProperties),
            texts.Get(AreaSelectionStringId.OpenPropertiesTooltip),
            nameof(IAreaSelectionContextMenuState.OpenPropertiesCommand),
            nameof(IAreaSelectionContextMenuState.CanOpenProperties)));
        Items.Add(CreateAction(texts.Get(AreaSelectionStringId.EditBlueprint),
            texts.Get(AreaSelectionStringId.EditBlueprintTooltip),
            nameof(IAreaSelectionContextMenuState.EditBlueprintCommand),
            nameof(IAreaSelectionContextMenuState.CanEditBlueprint)));
        Items.Add(CreateAction(texts.Get(AreaSelectionStringId.EditCopy),
            texts.Get(AreaSelectionStringId.EditCopyTooltip),
            nameof(IAreaSelectionContextMenuState.EditCopyCommand),
            nameof(IAreaSelectionContextMenuState.CanEditCopy)));

        // Hosts written before the edit commands existed do not implement them, and keep their menu.
        if (state is IAreaSelectionEditState)
            AddEditItems(texts);
    }

    private void AddEditItems(AreaSelectionTexts texts)
    {
        Items.Add(new Separator());
        Items.Add(CreateEdit(texts, AreaSelectionStringId.Cut, AreaSelectionStringId.CutTooltip,
            nameof(IAreaSelectionEditState.CutCommand), nameof(IAreaSelectionEditState.CanCut),
            new KeyGesture(Key.X, KeyModifiers.Control)));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.Copy, AreaSelectionStringId.CopyTooltip,
            nameof(IAreaSelectionEditState.CopyCommand), nameof(IAreaSelectionEditState.CanCopy),
            new KeyGesture(Key.C, KeyModifiers.Control)));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.Paste, AreaSelectionStringId.PasteTooltip,
            nameof(IAreaSelectionEditState.PasteCommand), nameof(IAreaSelectionEditState.CanPaste),
            new KeyGesture(Key.V, KeyModifiers.Control)));
        Items.Add(new Separator());
        Items.Add(CreateEdit(texts, AreaSelectionStringId.Duplicate, AreaSelectionStringId.DuplicateTooltip,
            nameof(IAreaSelectionEditState.DuplicateCommand), nameof(IAreaSelectionEditState.CanDuplicate),
            new KeyGesture(Key.D, KeyModifiers.Control)));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.Delete, AreaSelectionStringId.DeleteTooltip,
            nameof(IAreaSelectionEditState.DeleteCommand), nameof(IAreaSelectionEditState.CanDelete),
            new KeyGesture(Key.Delete)));
        Items.Add(new Separator());
        Items.Add(CreateEdit(texts, AreaSelectionStringId.DropToGround, AreaSelectionStringId.DropToGroundTooltip,
            nameof(IAreaSelectionEditState.DropToGroundCommand), nameof(IAreaSelectionEditState.CanDropToGround),
            new KeyGesture(Key.Space)));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.FocusCamera, AreaSelectionStringId.FocusCameraTooltip,
            nameof(IAreaSelectionEditState.FocusCameraCommand), nameof(IAreaSelectionEditState.CanFocusCamera),
            new KeyGesture(Key.F)));
        Items.Add(new Separator());
        Items.Add(CreateEdit(texts, AreaSelectionStringId.CreateBlueprint, AreaSelectionStringId.CreateBlueprintTooltip,
            nameof(IAreaSelectionEditState.CreateBlueprintCommand), nameof(IAreaSelectionEditState.CanCreateBlueprint),
            null));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.UpdateFromBlueprint, AreaSelectionStringId.UpdateFromBlueprintTooltip,
            nameof(IAreaSelectionEditState.UpdateFromBlueprintCommand), nameof(IAreaSelectionEditState.CanUpdateFromBlueprint),
            null));
        Items.Add(CreateEdit(texts, AreaSelectionStringId.SelectAllOfBlueprint, AreaSelectionStringId.SelectAllOfBlueprintTooltip,
            nameof(IAreaSelectionEditState.SelectAllOfBlueprintCommand), nameof(IAreaSelectionEditState.CanSelectAllOfBlueprint),
            null));
    }

    // The gesture is shown beside the item and nothing more: the host owns key handling.
    private static MenuItem CreateEdit(
        AreaSelectionTexts texts,
        AreaSelectionStringId header,
        AreaSelectionStringId tooltip,
        string commandProperty,
        string canExecuteProperty,
        KeyGesture? gesture)
    {
        var item = CreateAction(texts.Get(header), texts.Get(tooltip), commandProperty, canExecuteProperty);
        if (gesture != null)
            item.InputGesture = gesture;
        return item;
    }

    private static MenuItem CreateAction(string header, string tooltip, string commandProperty, string canExecuteProperty)
    {
        var item = new MenuItem { Header = header };
        ToolTip.SetTip(item, tooltip);
        item.Bind(MenuItem.CommandProperty, new Binding(commandProperty));
        item.Bind(MenuItem.IsEnabledProperty, new Binding(canExecuteProperty));
        return item;
    }
}
