namespace Nwn.Authoring.Fields
{
    /// <summary>One option of a <see cref="EditorKind.FixedChoices"/> field: the stored value and its caption.</summary>
    public sealed record FieldChoice(long Value, string Label);
}
