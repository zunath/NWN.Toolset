using Avalonia.Controls;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>Shared tag, position, heading and trigger-geometry presentation for a placed object.</summary>
public sealed partial class AreaInstanceDetailForm : UserControl
{
    public AreaInstanceDetailForm()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ChooseFacingEditor();
    }

    /// <summary>
    /// Shows the single heading angle when the state offers it (and has a heading at all), the raw
    /// orientation vector for a host state that predates it.
    /// </summary>
    private void ChooseFacingEditor()
    {
        var facing = DataContext as IAreaInstanceFacingState;
        var showVector = facing == null;
        var showAngle = facing is { HasFacing: true };

        FacingXCaption.IsVisible = showVector;
        FacingXInput.IsVisible = showVector;
        FacingYCaption.IsVisible = showVector;
        FacingYInput.IsVisible = showVector;
        FacingDegreesCaption.IsVisible = showAngle;
        FacingDegreesInput.IsVisible = showAngle;
    }
}
