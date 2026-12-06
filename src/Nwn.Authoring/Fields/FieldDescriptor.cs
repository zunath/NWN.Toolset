using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Fields
{
    /// <summary>
    /// Describes one editable field of a native document: where it lives in the GFF root,
    /// how it is presented, and which lookup feeds it. Descriptors are pure data — the editor
    /// view model interprets them against a JsonGffDocument.
    /// </summary>
    public sealed class FieldDescriptor
    {
        /// <summary>Display label in the editor.</summary>
        public required string Label { get; init; }

        /// <summary>GFF field name at the document root (e.g. "FirstName", "Appearance_Type").</summary>
        public required string FieldName { get; init; }

        public required EditorKind Kind { get; init; }

        /// <summary>
        /// GFF type used when the field is absent and must be created on first write. Must
        /// match the type nwn_gff uses for this field in the corpus.
        /// </summary>
        public GffFieldType FieldType { get; init; } = GffFieldType.Int;

        /// <summary>Lookup source for TwoDaDropdown fields (a well-known lookup key such as
        /// "appearance", "portraits", "placeables", "doortypes", "factions").</summary>
        public string? LookupKey { get; init; }

        /// <summary>Optional tooltip/help text.</summary>
        public string? Description { get; init; }

        public bool IsReadOnly { get; init; }

        /// <summary>
        /// True when a text or localized-string field is prose rather than a single-line value.
        /// The editor gives these fields a taller box and accepts embedded line breaks.
        /// </summary>
        public bool IsMultiline { get; init; }

        /// <summary>
        /// True when this field must name a real row or enum value, so its editor offers no "(None)".
        /// </summary>
        /// <remarks>
        /// A dropdown gets a synthetic "(None)" so an optional lookup can be cleared. On a field that has
        /// no such state - an item's Base Item, a trigger's Type - picking it wrote the unset sentinel
        /// (-1) into an int the engine expects to be a valid row, which is not a value the editor should
        /// be able to produce at all.
        /// </remarks>
        public bool IsRequired { get; init; }

        /// <summary>
        /// Name of a struct field at the document root that holds this field, or null when the field
        /// is a root field. The struct is created only when a changed value is first written to it.
        /// </summary>
        public string? ParentStruct { get; init; }

        /// <summary>GFF struct id given to <see cref="ParentStruct"/> when it has to be created.</summary>
        public uint ParentStructId { get; init; }

        /// <summary>Lowest value of a <see cref="EditorKind.Slider"/> field.</summary>
        public long? Minimum { get; init; }

        /// <summary>Highest value of a <see cref="EditorKind.Slider"/> field.</summary>
        public long? Maximum { get; init; }

        /// <summary>Text shown after a slider's number, such as "%".</summary>
        public string? Suffix { get; init; }

        /// <summary>The bit a <see cref="EditorKind.BitToggle"/> field edits, as a mask (4 for the third bit).</summary>
        public long BitMask { get; init; }

        /// <summary>Caption of the "bit clear" option of a <see cref="EditorKind.BitToggle"/> field.</summary>
        public string? OffLabel { get; init; }

        /// <summary>Caption of the "bit set" option of a <see cref="EditorKind.BitToggle"/> field.</summary>
        public string? OnLabel { get; init; }

        /// <summary>The options of a <see cref="EditorKind.FixedChoices"/> field.</summary>
        public IReadOnlyList<FieldChoice>? Choices { get; init; }
    }
}
