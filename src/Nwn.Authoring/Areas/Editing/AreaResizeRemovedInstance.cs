using Nwn.Authoring.Resources;

namespace Nwn.Authoring.Areas.Editing;

/// <summary>
/// A placed instance a resize would delete because its shifted position leaves the new bounds.
/// <see cref="Type"/> is null for encounters, which have no resource type of their own.
/// </summary>
public sealed record AreaResizeRemovedInstance(
    string ListName,
    ModuleResourceType? Type,
    int Index,
    string? Tag,
    float X,
    float Y);
