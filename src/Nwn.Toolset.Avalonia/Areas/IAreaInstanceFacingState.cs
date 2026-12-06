using System.ComponentModel;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>
/// A placed-object form state that edits the heading as one angle in degrees. The shared detail
/// form feature-detects this on its data context and falls back to the raw orientation vector
/// when a host's state does not implement it.
/// </summary>
public interface IAreaInstanceFacingState : INotifyPropertyChanged
{
    /// <summary>The heading in degrees, 0 (east) up to 360, counter-clockwise; assigning wraps.</summary>
    double DetailFacingDegrees { get; set; }

    /// <summary>False for kinds with no heading (ambient sounds).</summary>
    bool HasFacing { get; }

    /// <summary>Caption of the heading box.</summary>
    string FacingLabel { get; }
}
