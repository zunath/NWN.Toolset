using Avalonia.Controls;

namespace Nwn.Toolset.Avalonia.Fields.Views;

/// <summary>Edits a <see cref="ColorFieldViewModel"/>: a swatch with a colour picker, and #RRGGBB text.</summary>
public sealed partial class ColorFieldEditor : UserControl
{
    public ColorFieldEditor() => InitializeComponent();

    // Closing the picker writes whatever it still holds, so a colour picked and dismissed within
    // the commit delay is not lost.
    private void OnPickerClosed(object? sender, EventArgs e) =>
        (DataContext as ColorFieldViewModel)?.CommitPickerColor();
}
