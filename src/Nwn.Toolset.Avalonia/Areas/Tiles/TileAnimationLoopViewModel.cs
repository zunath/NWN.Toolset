using CommunityToolkit.Mvvm.ComponentModel;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>One animation loop checkbox; <see cref="IsOn"/> is null (indeterminate) while the selected tiles disagree.</summary>
public sealed class TileAnimationLoopViewModel : ObservableObject
{
    private readonly Action<bool> _commit;
    private bool? _isOn;
    private bool _showing;

    public string Label { get; }

    public bool? IsOn
    {
        get => _isOn;
        set
        {
            if (!SetProperty(ref _isOn, value) || _showing || value == null)
                return;
            _commit(value.Value);
        }
    }

    public TileAnimationLoopViewModel(string label, Action<bool> commit)
    {
        Label = label;
        _commit = commit;
    }

    public void Show(bool? isOn)
    {
        _showing = true;
        try
        {
            IsOn = isOn;
        }
        finally
        {
            _showing = false;
        }
    }
}
