namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>Which extra editing gestures the viewport currently offers, so a host can show the matching hint.</summary>
public enum AreaViewportEditHint
{
    /// <summary>Nothing beyond the ordinary move and turn gestures.</summary>
    None,

    /// <summary>One trigger is selected: its vertices can be dragged, added and removed.</summary>
    TriggerVertices,

    /// <summary>The selection can be scaled with Ctrl and the mouse wheel.</summary>
    ScaleSelection,

    /// <summary>A trigger polygon is being drawn.</summary>
    DrawTrigger,
}
