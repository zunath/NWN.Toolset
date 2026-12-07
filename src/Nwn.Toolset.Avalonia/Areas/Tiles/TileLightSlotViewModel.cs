using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>
/// One light picker. <see cref="Selected"/> is null while the selected tiles disagree, and the
/// document is only written when the user picks a colour, never when the view just displays one.
/// </summary>
public sealed class TileLightSlotViewModel : ObservableObject
{
    private static readonly Color UnknownColor = Color.FromRgb(0x6C, 0x76, 0x83);
    private readonly Action<int> _commit;
    private TileLightOption? _selected;
    private bool _showing;

    public string Label { get; }

    public ObservableCollection<TileLightOption> Options { get; }

    public TileLightOption? Selected
    {
        get => _selected;
        set
        {
            if (!SetProperty(ref _selected, value) || _showing || value == null)
                return;
            _commit(value.Id);
        }
    }

    public TileLightSlotViewModel(string label, IEnumerable<TileLightOption> options, Action<int> commit)
    {
        Label = label;
        Options = new ObservableCollection<TileLightOption>(options);
        _commit = commit;
    }

    /// <summary>Shows the colour id of the selection, or nothing when mixed or no tile is selected.</summary>
    public void Show(int? colorId)
    {
        _showing = true;
        try
        {
            if (colorId is not { } id)
            {
                Selected = null;
                return;
            }

            // A value outside the table still has to be visible, or the picker would look empty.
            var option = Options.FirstOrDefault(candidate => candidate.Id == id);
            if (option == null)
            {
                option = new TileLightOption(id, "?", UnknownColor);
                Options.Add(option);
            }
            Selected = option;
        }
        finally
        {
            _showing = false;
        }
    }
}
