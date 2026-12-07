using Nwn.Authoring.Behaviors;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Authoring.Areas.Properties;

/// <summary>One native area property: where it is stored and how it is edited.</summary>
/// <param name="Id">The field's stable id.</param>
/// <param name="Kind">The kind of value the catalog stores.</param>
/// <param name="FieldType">The GFF type the field is stored as.</param>
/// <param name="IsReadOnly">Shown but never edited.</param>
/// <param name="MaxLength">Longest text accepted, or 0 for no catalog limit.</param>
/// <param name="NativeName">The GFF field name, inside <paramref name="ParentStruct"/> when that is set.</param>
/// <param name="IsColor">A packed 0x00BBGGRR colour.</param>
/// <param name="ParentStruct">The root struct field holding this one (GIT "AreaProperties"), or null for a root field.</param>
/// <param name="ParentStructId">The GFF struct id used when the parent struct has to be created.</param>
/// <param name="BitMask">Non-zero makes the field one bit of an integer, edited as a two-option toggle.</param>
/// <param name="Minimum">With <paramref name="Maximum"/>, makes the field a slider.</param>
/// <param name="Maximum">Highest slider value.</param>
/// <param name="Suffix">Text after a slider's number, such as "%".</param>
/// <param name="FixedChoices">Stored values of a field chosen from a short list declared in code; the host text supplies the captions.</param>
/// <param name="IsScript">A script resref slot.</param>
/// <param name="IsMultiline">A text field holding prose.</param>
/// <param name="HasAudioPreview">A music or ambient sound choice the host may preview.</param>
public sealed record AreaPropertyField(
    AreaPropertyFieldId Id,
    string NativeName,
    BehaviorFieldKind Kind,
    GffFieldType FieldType,
    bool IsReadOnly = false,
    int MaxLength = 0,
    bool IsColor = false,
    string? ParentStruct = null,
    uint ParentStructId = 0,
    long BitMask = 0,
    long? Minimum = null,
    long? Maximum = null,
    string? Suffix = null,
    IReadOnlyList<long>? FixedChoices = null,
    bool IsScript = false,
    bool IsMultiline = false,
    bool HasAudioPreview = false);
