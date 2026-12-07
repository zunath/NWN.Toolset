namespace Nwn.Toolset.Avalonia.Fields;

/// <summary>A titled group of field editors, rendered as one expandable section.</summary>
public sealed record EditorGroup(string Title, IReadOnlyList<FieldViewModel> Fields)
{
    /// <summary>
    /// A stable identifier of the group that does not change with its caption, so a host can pick
    /// one group out of a page ("Lighting"). Null for groups that declare none.
    /// </summary>
    public string? Id { get; init; }
}
