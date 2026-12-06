namespace Nwn.Authoring.Fields
{
    /// <summary>
    /// The kind of control a field descriptor binds to in a schema-driven editor. The host UI layer
    /// maps each kind to an Avalonia control template; the Domain layer only carries intent.
    /// </summary>
    public enum EditorKind
    {
        /// <summary>Single-line text (cexostring).</summary>
        Text,

        /// <summary>Resref text with the 16-character/lowercase constraint surfaced.</summary>
        ResRef,

        /// <summary>Integer numeric field (byte/word/short/dword/int).</summary>
        Integer,

        /// <summary>Float numeric field.</summary>
        Float,

        /// <summary>Boolean rendered as a checkbox over a byte 0/1 field.</summary>
        Check,

        /// <summary>Localized string (cexolocstring language-0 text + strref display).</summary>
        LocString,

        /// <summary>Integer id resolved against a 2DA-backed lookup (dropdown).</summary>
        TwoDaDropdown,

        /// <summary>Script slot: resref text (script picker in a later package).</summary>
        ScriptSlot,

        /// <summary>The local-variable table grid.</summary>
        VarTableGrid,

        /// <summary>
        /// A resref naming another module resource, offered as a list of what exists. Still
        /// free-text underneath: the value may legitimately name hak or base-game content.
        /// <see cref="FieldDescriptor.LookupKey"/> carries the resource extension ("dlg").
        /// </summary>
        ResourcePicker,

        /// <summary>
        /// A colour packed into a dword the way the engine stores area light and fog colours:
        /// 0x00BBGGRR, red in the low byte. Edited as a swatch with #RRGGBB entry.
        /// </summary>
        Color,

        /// <summary>
        /// One bit of an integer field (<see cref="FieldDescriptor.BitMask"/>) shown as a two-option
        /// segmented control. Writing flips only that bit and leaves its neighbours alone.
        /// </summary>
        BitToggle,

        /// <summary>
        /// An integer bounded by <see cref="FieldDescriptor.Minimum"/> and
        /// <see cref="FieldDescriptor.Maximum"/>, edited with a slider and a compact number box.
        /// </summary>
        Slider,

        /// <summary>
        /// An integer chosen from the options declared in <see cref="FieldDescriptor.Choices"/>
        /// rather than from a 2DA.
        /// </summary>
        FixedChoices
    }
}
