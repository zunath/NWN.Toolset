using Nwn.Authoring.Resources;
using Nwn.Preview.Areas;
namespace Nwn.Toolset.Avalonia.Areas.Contents;

/// <summary>Maps the panel's native list types onto the viewport's marker kinds.</summary>
public static class AreaContentsKindMap
{
    /// <summary>The marker kind the viewport draws for <paramref name="type"/>, or null for a type it does not draw.</summary>
    public static InstanceMarkerKind? ToMarkerKind(ModuleResourceType type) => type switch
    {
        ModuleResourceType.Utc => InstanceMarkerKind.Creature,
        ModuleResourceType.Utd => InstanceMarkerKind.Door,
        ModuleResourceType.Uti => InstanceMarkerKind.Item,
        ModuleResourceType.Utp => InstanceMarkerKind.Placeable,
        ModuleResourceType.Uts => InstanceMarkerKind.Sound,
        ModuleResourceType.Utm => InstanceMarkerKind.Store,
        ModuleResourceType.Utt => InstanceMarkerKind.Trigger,
        ModuleResourceType.Utw => InstanceMarkerKind.Waypoint,
        _ => null
    };
}
