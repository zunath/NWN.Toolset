namespace Nwn.Toolset.Avalonia.Areas.Contents;

/// <summary>
/// Optional companion to <see cref="IAreaContentsActions"/> for row actions the map menu also has. Focus and
/// Delete already exist on the base interface; this adds Duplicate. The row's Duplicate item shows only when
/// the host implements it.
/// </summary>
public interface IAreaContentsEditActions
{
    /// <summary>Duplicates the given instances as one undoable edit and returns whether anything changed.</summary>
    bool Duplicate(IReadOnlyList<AreaContentsIdentity> identities);
}
