using Avalonia.Controls;

namespace Nwn.Toolset.Avalonia.Areas.Tiles.Views;

/// <summary>
/// The shared tile inspector view; the host sets its DataContext to a
/// <see cref="TileInspectorViewModel"/> and places it in the inspector's Tile tab.
/// </summary>
public partial class TileInspectorView : UserControl
{
    public TileInspectorView() => InitializeComponent();
}
