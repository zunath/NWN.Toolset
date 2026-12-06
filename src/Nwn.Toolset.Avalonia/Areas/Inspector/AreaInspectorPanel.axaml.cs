using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Nwn.Toolset.Avalonia.Localization;

namespace Nwn.Toolset.Avalonia.Areas.Inspector;

/// <summary>
/// The area inspector docked beside the map: Selection, Area and Tile tabs over host-supplied
/// content, an empty-state line for a tab with nothing to show, and one scroll position per tab.
/// </summary>
/// <remarks>
/// The panel decides nothing about documents or selection. The host sets each tab's content and,
/// usually, switches <see cref="SelectedTab"/> when the builder picks an object or a tile; the
/// builder can still pick any tab themselves.
/// </remarks>
public partial class AreaInspectorPanel : UserControl
{
    public static readonly StyledProperty<object?> SelectionContentProperty =
        AvaloniaProperty.Register<AreaInspectorPanel, object?>(nameof(SelectionContent));

    public static readonly StyledProperty<object?> AreaContentProperty =
        AvaloniaProperty.Register<AreaInspectorPanel, object?>(nameof(AreaContent));

    public static readonly StyledProperty<object?> TileContentProperty =
        AvaloniaProperty.Register<AreaInspectorPanel, object?>(nameof(TileContent));

    public static readonly StyledProperty<AreaInspectorTab> SelectedTabProperty =
        AvaloniaProperty.Register<AreaInspectorPanel, AreaInspectorTab>(nameof(SelectedTab),
            AreaInspectorTab.Area, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> ShowTileTabProperty =
        AvaloniaProperty.Register<AreaInspectorPanel, bool>(nameof(ShowTileTab), true);

    private readonly Dictionary<AreaInspectorTab, Vector> _scrollOffsets = new();
    private readonly AreaInspectorTexts _texts;
    private ToggleButton _selectionTab = null!;
    private ToggleButton _areaTab = null!;
    private ToggleButton _tileTab = null!;
    private ScrollViewer _scroll = null!;
    private ContentPresenter _selectionPresenter = null!;
    private ContentPresenter _areaPresenter = null!;
    private ContentPresenter _tilePresenter = null!;
    private TextBlock _selectionEmpty = null!;
    private TextBlock _areaEmpty = null!;
    private TextBlock _tileEmpty = null!;
    private AreaInspectorTab _shownTab;

    public AreaInspectorPanel() : this(AreaInspectorTexts.English) { }

    /// <param name="texts">Tab captions and empty-state lines; English when omitted.</param>
    public AreaInspectorPanel(AreaInspectorTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        _texts = texts;
        InitializeComponent();
        _shownTab = SelectedTab;
        Apply();
    }

    /// <summary>What the Selection tab shows: the selected object's editor, or null for nothing selected.</summary>
    public object? SelectionContent
    {
        get => GetValue(SelectionContentProperty);
        set => SetValue(SelectionContentProperty, value);
    }

    /// <summary>What the Area tab shows: the area's settings.</summary>
    public object? AreaContent
    {
        get => GetValue(AreaContentProperty);
        set => SetValue(AreaContentProperty, value);
    }

    /// <summary>What the Tile tab shows: the selected tile's settings, or null for no tile selected.</summary>
    public object? TileContent
    {
        get => GetValue(TileContentProperty);
        set => SetValue(TileContentProperty, value);
    }

    /// <summary>The tab on show. Two-way by default so a host view model can follow and drive it.</summary>
    public AreaInspectorTab SelectedTab
    {
        get => GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty, value);
    }

    /// <summary>Whether the Tile tab exists at all, for hosts whose areas have no tiles to inspect.</summary>
    public bool ShowTileTab
    {
        get => GetValue(ShowTileTabProperty);
        set => SetValue(ShowTileTabProperty, value);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        _selectionTab = this.FindControl<ToggleButton>("SelectionTabButton")!;
        _areaTab = this.FindControl<ToggleButton>("AreaTabButton")!;
        _tileTab = this.FindControl<ToggleButton>("TileTabButton")!;
        _scroll = this.FindControl<ScrollViewer>("ContentScroll")!;
        _selectionPresenter = this.FindControl<ContentPresenter>("SelectionPresenter")!;
        _areaPresenter = this.FindControl<ContentPresenter>("AreaPresenter")!;
        _tilePresenter = this.FindControl<ContentPresenter>("TilePresenter")!;
        _selectionEmpty = this.FindControl<TextBlock>("SelectionEmpty")!;
        _areaEmpty = this.FindControl<TextBlock>("AreaEmpty")!;
        _tileEmpty = this.FindControl<TextBlock>("TileEmpty")!;

        _selectionTab.Content = _texts.Get(AreaInspectorStringId.SelectionTab);
        _areaTab.Content = _texts.Get(AreaInspectorStringId.AreaTab);
        _tileTab.Content = _texts.Get(AreaInspectorStringId.TileTab);
        ToolTip.SetTip(_selectionTab, _texts.Get(AreaInspectorStringId.SelectionTabTooltip));
        ToolTip.SetTip(_areaTab, _texts.Get(AreaInspectorStringId.AreaTabTooltip));
        ToolTip.SetTip(_tileTab, _texts.Get(AreaInspectorStringId.TileTabTooltip));
        _selectionEmpty.Text = _texts.Get(AreaInspectorStringId.NoSelection);
        _areaEmpty.Text = _texts.Get(AreaInspectorStringId.NoArea);
        _tileEmpty.Text = _texts.Get(AreaInspectorStringId.NoTile);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectionContentProperty || change.Property == AreaContentProperty ||
            change.Property == TileContentProperty || change.Property == SelectedTabProperty ||
            change.Property == ShowTileTabProperty)
        {
            if (_scroll != null)
                Apply();
        }
    }

    private void OnTabClicked(object? sender, RoutedEventArgs e)
    {
        SelectedTab = ReferenceEquals(sender, _selectionTab) ? AreaInspectorTab.Selection
            : ReferenceEquals(sender, _tileTab) ? AreaInspectorTab.Tile
            : AreaInspectorTab.Area;
        // A click on the tab already showing would otherwise uncheck it.
        Apply();
    }

    private void Apply()
    {
        var tab = SelectedTab == AreaInspectorTab.Tile && !ShowTileTab ? AreaInspectorTab.Area : SelectedTab;
        if (tab != _shownTab)
        {
            _scrollOffsets[_shownTab] = _scroll.Offset;
            _shownTab = tab;
        }

        _tileTab.IsVisible = ShowTileTab;
        _selectionTab.IsChecked = tab == AreaInspectorTab.Selection;
        _areaTab.IsChecked = tab == AreaInspectorTab.Area;
        _tileTab.IsChecked = tab == AreaInspectorTab.Tile;

        Show(_selectionPresenter, _selectionEmpty, SelectionContent, tab == AreaInspectorTab.Selection);
        Show(_areaPresenter, _areaEmpty, AreaContent, tab == AreaInspectorTab.Area);
        Show(_tilePresenter, _tileEmpty, TileContent, tab == AreaInspectorTab.Tile);

        var offset = _scrollOffsets.TryGetValue(tab, out var saved) ? saved : default;
        _scroll.Offset = offset;
    }

    private static void Show(ContentPresenter presenter, TextBlock empty, object? content, bool isActive)
    {
        if (!ReferenceEquals(presenter.Content, content))
            presenter.Content = content;
        presenter.IsVisible = isActive && content != null;
        empty.IsVisible = isActive && content == null;
    }
}
