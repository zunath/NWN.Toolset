using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Nwn.Toolset.Avalonia.Areas.Properties.Views;

/// <summary>
/// Lets the mouse wheel scroll the surrounding page when a <see cref="DataGrid"/> cannot scroll any
/// further in that direction.
/// </summary>
/// <remarks>
/// A grid consumes every wheel tick over it, even when its own scroll bar is already at that end or
/// when it has nothing to scroll, so a pointer resting on a short instance list froze the whole page.
/// The host attaches this as a tunnel handler on an ancestor; a grid that can still move keeps the
/// wheel to itself, which is what lets a long list be scrolled at all.
/// </remarks>
internal static class DataGridWheelForwarding
{
    private const double LineHeight = 48;

    /// <summary>Registers the forwarding on <paramref name="host"/> and everything inside it.</summary>
    public static void Attach(Control host) =>
        host.AddHandler(InputElement.PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);

    private static void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.Handled || e.Source is not Visual source)
            return;

        var grid = source as DataGrid ?? source.FindAncestorOfType<DataGrid>();
        if (grid == null || CanScroll(grid, e.Delta.Y))
            return;

        var page = grid.FindAncestorOfType<ScrollViewer>();
        if (page == null)
            return;

        var maxOffset = Math.Max(0, page.Extent.Height - page.Viewport.Height);
        var next = Math.Clamp(page.Offset.Y - e.Delta.Y * LineHeight, 0, maxOffset);
        page.Offset = new Vector(page.Offset.X, next);
        e.Handled = true;
    }

    private static bool CanScroll(DataGrid grid, double deltaY)
    {
        var bar = grid.GetVisualDescendants().OfType<ScrollBar>()
            .FirstOrDefault(candidate => candidate.Orientation == Orientation.Vertical);
        if (bar == null || !bar.IsVisible || bar.Maximum <= bar.Minimum)
            return false;

        return deltaY > 0 ? bar.Value > bar.Minimum : bar.Value < bar.Maximum;
    }
}
