using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Nwn.Toolset.Avalonia.Areas.Properties;
using Nwn.Toolset.Avalonia.Localization;

namespace Nwn.Toolset.Avalonia.Areas.Inspector;

/// <summary>
/// The inspector's Area tab: an <see cref="AreaPropertiesPageViewModel"/>'s setting groups drawn as
/// foldable cards.
/// </summary>
public partial class AreaSettingsView : UserControl
{
    public AreaSettingsView() : this(AreaInspectorTexts.English) { }

    /// <param name="texts">The fold-all captions; English when omitted.</param>
    public AreaSettingsView(AreaInspectorTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        AvaloniaXamlLoader.Load(this);
        this.FindControl<Button>("ExpandAllButton")!.Content = texts.Get(AreaInspectorStringId.ExpandAllCards);
        this.FindControl<Button>("CollapseAllButton")!.Content = texts.Get(AreaInspectorStringId.CollapseAllCards);
    }

    private void OnExpandAll(object? sender, RoutedEventArgs e) =>
        (DataContext as AreaPropertiesPageViewModel)?.ExpandAllCards();

    private void OnCollapseAll(object? sender, RoutedEventArgs e) =>
        (DataContext as AreaPropertiesPageViewModel)?.CollapseAllCards();
}
