using Nwn.Authoring.Resources;
namespace Nwn.Toolset.Avalonia.Areas.Contents;

/// <summary>
/// Optional companion to <see cref="IAreaContentsActions"/>: the host hides or shows a kind of object in the map.
/// The panel only reports the choice and remembers it for the session; whether it is persisted, and applying
/// it to the viewport (<see cref="AreaContentsKindMap"/> turns the type into the viewport's marker kind), is
/// the host's call. Feature-detected on the actions object passed to <see cref="AreaContentsViewModel.SetContents"/>.
/// </summary>
public interface IAreaContentsVisibilityActions
{
    void SetKindHidden(ModuleResourceType resourceType, bool hidden);
}
