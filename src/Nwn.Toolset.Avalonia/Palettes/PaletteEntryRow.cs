using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Nwn.Toolset.Avalonia.Palettes;

/// <summary>Mutable presentation state for an immutable palette entry.</summary>
public partial class PaletteEntryRow : ObservableObject
{
    public PaletteEntryRow(PaletteEntrySnapshot snapshot, long snapshotRevision)
    {
        Snapshot = snapshot;
        SnapshotRevision = snapshotRevision;
    }

    public PaletteEntrySnapshot Snapshot { get; }

    public PaletteEntryId Id => Snapshot.Id;

    public PaletteEntryKind Kind => Snapshot.Kind;

    public string ResRef => Snapshot.ResRef;

    public string Name => Snapshot.Name;

    public string Subtitle => Snapshot.Subtitle;

    public bool IsTile => Snapshot.Kind == PaletteEntryKind.Tile;

    public bool HasCategoryPath => !string.IsNullOrEmpty(CategoryPath);

    public string? CategoryPath { get; init; }

    public long SnapshotRevision { get; }

    public bool PreviewRequested { get; set; }

    public bool HasPreview => Preview is not null;

    [ObservableProperty]
    private Bitmap? _preview;

    partial void OnPreviewChanged(Bitmap? value) => OnPropertyChanged(nameof(HasPreview));

    /// <summary>
    /// The letter drawn in place of a thumbnail: the name's first letter or digit, so a bracketed
    /// label such as "(Eraser)" shows "E" rather than its opening bracket.
    /// </summary>
    public string Glyph
    {
        get
        {
            var first = Name?.FirstOrDefault(char.IsLetterOrDigit) ?? default;
            return first == default ? "?" : char.ToUpperInvariant(first).ToString();
        }
    }
}
