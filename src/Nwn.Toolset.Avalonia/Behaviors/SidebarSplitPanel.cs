using Avalonia;
using Avalonia.Controls;

namespace Nwn.Toolset.Avalonia.Behaviors
{
    /// <summary>
    /// Lays a fixed-width sidebar beside its content, or stacks the sidebar above the content once the
    /// pane is too narrow for both.
    /// </summary>
    /// <remarks>
    /// The behavior editors were laid out as a two-column grid (a 190 or 210 px rail beside the form),
    /// which is right in a document tab and leaves 150 px for the form in a 360 px inspector. Like
    /// <see cref="LabeledFieldPanel"/>, this changes shape instead of clipping: stacked, the rail sits
    /// above the form, capped in height so a long behavior list does not push the form off screen, and
    /// the form takes the whole width. Exactly two children: the sidebar, then the content. An
    /// unconstrained width (a measure pass inside an auto-sized parent) counts as wide.
    /// </remarks>
    public sealed class SidebarSplitPanel : Panel
    {
        /// <summary>Width of the sidebar column when side by side.</summary>
        public static readonly StyledProperty<double> SidebarWidthProperty =
            AvaloniaProperty.Register<SidebarSplitPanel, double>(nameof(SidebarWidth), 210);

        /// <summary>Width below which the sidebar stacks above the content.</summary>
        public static readonly StyledProperty<double> StackBelowProperty =
            AvaloniaProperty.Register<SidebarSplitPanel, double>(nameof(StackBelow), 520);

        /// <summary>The tallest the sidebar grows when stacked; it scrolls inside that height.</summary>
        public static readonly StyledProperty<double> StackedSidebarMaxHeightProperty =
            AvaloniaProperty.Register<SidebarSplitPanel, double>(nameof(StackedSidebarMaxHeight), 240);

        private bool _stacked;

        static SidebarSplitPanel() =>
            AffectsMeasure<SidebarSplitPanel>(SidebarWidthProperty, StackBelowProperty, StackedSidebarMaxHeightProperty);

        /// <summary>Width of the sidebar column when side by side.</summary>
        public double SidebarWidth
        {
            get => GetValue(SidebarWidthProperty);
            set => SetValue(SidebarWidthProperty, value);
        }

        /// <summary>Width below which the sidebar stacks above the content.</summary>
        public double StackBelow
        {
            get => GetValue(StackBelowProperty);
            set => SetValue(StackBelowProperty, value);
        }

        /// <summary>The tallest the sidebar grows when stacked.</summary>
        public double StackedSidebarMaxHeight
        {
            get => GetValue(StackedSidebarMaxHeightProperty);
            set => SetValue(StackedSidebarMaxHeightProperty, value);
        }

        /// <summary>Whether the panel is currently stacked, for tests.</summary>
        public bool IsStacked => _stacked;

        protected override Size MeasureOverride(Size availableSize)
        {
            if (Children.Count < 2)
                return base.MeasureOverride(availableSize);

            var sidebar = Children[0];
            var content = Children[1];
            _stacked = !double.IsInfinity(availableSize.Width) && availableSize.Width < StackBelow;

            if (_stacked)
            {
                sidebar.Measure(new Size(
                    availableSize.Width,
                    Math.Min(StackedSidebarMaxHeight, availableSize.Height)));
                var remaining = double.IsInfinity(availableSize.Height)
                    ? double.PositiveInfinity
                    : Math.Max(0, availableSize.Height - sidebar.DesiredSize.Height);
                content.Measure(new Size(availableSize.Width, remaining));
                return new Size(
                    Math.Max(sidebar.DesiredSize.Width, content.DesiredSize.Width),
                    sidebar.DesiredSize.Height + content.DesiredSize.Height);
            }

            sidebar.Measure(new Size(SidebarWidth, availableSize.Height));
            var contentWidth = double.IsInfinity(availableSize.Width)
                ? double.PositiveInfinity
                : Math.Max(0, availableSize.Width - SidebarWidth);
            content.Measure(new Size(contentWidth, availableSize.Height));
            return new Size(
                double.IsInfinity(availableSize.Width)
                    ? SidebarWidth + content.DesiredSize.Width
                    : availableSize.Width,
                Math.Max(sidebar.DesiredSize.Height, content.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (Children.Count < 2)
                return base.ArrangeOverride(finalSize);

            var sidebar = Children[0];
            var content = Children[1];
            if (_stacked)
            {
                var sidebarHeight = Math.Min(sidebar.DesiredSize.Height, finalSize.Height);
                sidebar.Arrange(new Rect(0, 0, finalSize.Width, sidebarHeight));
                content.Arrange(new Rect(0, sidebarHeight, finalSize.Width, Math.Max(0, finalSize.Height - sidebarHeight)));
                return finalSize;
            }

            sidebar.Arrange(new Rect(0, 0, SidebarWidth, finalSize.Height));
            content.Arrange(new Rect(SidebarWidth, 0, Math.Max(0, finalSize.Width - SidebarWidth), finalSize.Height));
            return finalSize;
        }
    }
}
