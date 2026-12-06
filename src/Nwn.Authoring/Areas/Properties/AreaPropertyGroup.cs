namespace Nwn.Authoring.Areas.Properties;

/// <param name="Id">The group's stable id.</param>
/// <param name="Fields">The group's fields in display order.</param>
/// <param name="Document">The native document whose fields the group edits.</param>
public sealed record AreaPropertyGroup(
    AreaPropertyGroupId Id,
    IReadOnlyList<AreaPropertyField> Fields,
    AreaPropertyDocumentKind Document = AreaPropertyDocumentKind.Area);
