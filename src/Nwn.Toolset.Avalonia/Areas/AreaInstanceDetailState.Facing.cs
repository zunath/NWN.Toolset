using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Resources;

namespace Nwn.Toolset.Avalonia.Areas;

// The heading as one angle. Storage stays what InstanceFieldMap already writes (Bearing for
// placeables and doors, a unit vector for the rest); this is only a friendlier way to enter it.
public partial class AreaInstanceDetailState
{
    private double _detailFacingDegrees;

    /// <inheritdoc />
    public bool HasFacing => _type != ModuleResourceType.Uts;

    /// <inheritdoc />
    public string FacingLabel => InstanceLabels.Facing;

    /// <inheritdoc />
    public double DetailFacingDegrees
    {
        get => _detailFacingDegrees;
        set
        {
            var wrapped = double.IsFinite(value) ? InstanceFieldMap.WrapDegrees(value) : value;
            if (wrapped.Equals(_detailFacingDegrees))
            {
                // The box was handed 400 while 40 is already stored: push 40 back so it does not keep
                // showing a number the document does not hold.
                if (!wrapped.Equals(value))
                    OnPropertyChanged();
                return;
            }

            SetTransformValue(ref _detailFacingDegrees, wrapped, ApplyFacing, displayDecimals: 2);
        }
    }

    private bool ApplyFacing()
    {
        if (!IsFiniteSingle(_detailFacingDegrees))
            return false;

        var degrees = _detailFacingDegrees;
        var applied = TryApply(_editDescriptions.Facing, instance =>
            InstanceFieldMap.SetFacingDegrees(_type, instance, degrees));
        if (applied)
            SyncFacingFromInstance();
        return applied;
    }

    /// <summary>
    /// Re-reads both heading representations from the document after either one was edited, so the
    /// vector boxes and the angle box never disagree.
    /// </summary>
    private void SyncFacingFromInstance()
    {
        if (_currentInstance is not { } instance)
            return;

        var wasLoading = _loading;
        _loading = true;
        try
        {
            var (xOrientation, yOrientation) = InstanceFieldMap.GetOrientation(_type, instance);
            SetDetailXOrientation(xOrientation);
            SetDetailYOrientation(yOrientation);
            SetDetailFacingDegrees(InstanceFieldMap.GetFacingDegrees(_type, instance));
        }
        finally
        {
            _loading = wasLoading;
        }
    }

    private void SetDetailFacingDegrees(double value) =>
        SetProperty(ref _detailFacingDegrees, value, nameof(DetailFacingDegrees));
}
