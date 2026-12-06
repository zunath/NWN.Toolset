using Avalonia.Controls;

namespace Nwn.Toolset.Avalonia.Areas.Properties.Views;

/// <summary>
/// The editors for the selected instance of one <see cref="AreaInstanceSectionViewModel"/>: position,
/// heading, visual transform, comment, local variables and the kind's typed behavior editor. The
/// Properties page hosts it under each section's grid; an inspector can host the same view in a
/// narrow docked column.
/// </summary>
public sealed partial class AreaInstanceSelectionView : UserControl
{
    public AreaInstanceSelectionView()
    {
        InitializeComponent();
        DataGridWheelForwarding.Attach(this);
    }
}
