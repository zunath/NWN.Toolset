using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nwn.Authoring.Areas.Properties;
using Nwn.Authoring.Fields;
using Nwn.Toolset.Avalonia.Fields;

namespace Nwn.Toolset.Avalonia.Areas.Properties;

/// <summary>
/// A music or ambient sound dropdown with a Play/Stop button beside it, driven by the host's
/// <see cref="IAreaAudioPreview"/>.
/// </summary>
public partial class AudioPreviewDropdownFieldViewModel : DropdownFieldViewModel
{
    private readonly IAreaAudioPreview _preview;
    private readonly AreaPropertyFieldId _fieldId;
    private readonly string _playText;
    private readonly string _stopText;

    /// <summary>Whether the sound is playing from this button.</summary>
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    [NotifyPropertyChangedFor(nameof(ButtonGlyph))]
    [ObservableProperty]
    private bool _isPlaying;

    public AudioPreviewDropdownFieldViewModel(
        FieldDescriptor descriptor,
        EditorFieldContext context,
        IReadOnlyList<LookupOption> options,
        AreaPropertyFieldId fieldId,
        IAreaAudioPreview preview,
        AreaPropertiesTexts texts)
        : base(descriptor, context, options)
    {
        _preview = preview;
        _fieldId = fieldId;
        _playText = texts.Get(AreaPropertiesStringId.PreviewPlay);
        _stopText = texts.Get(AreaPropertiesStringId.PreviewStop);
        PreviewTooltip = texts.Get(AreaPropertiesStringId.PreviewTooltip);
        PropertyChanged += (_, e) =>
        {
            // A new choice is a different sound, so the one still playing no longer matches the box.
            if (e.PropertyName == nameof(SelectedOption) && IsPlaying)
            {
                _preview.Stop();
                IsPlaying = false;
            }
        };
    }

    /// <summary>Whether the host can preview sound right now; the button is hidden otherwise.</summary>
    public bool IsPreviewAvailable => _preview.IsAvailable;

    /// <summary>"Play" while idle, "Stop" while playing.</summary>
    public string ButtonText => IsPlaying ? _stopText : _playText;

    /// <summary>
    /// What the button shows: a play or stop glyph, so the dropdown beside it keeps the width a
    /// sound's name needs. <see cref="ButtonText"/> names it for the tooltip and screen readers.
    /// </summary>
    public string ButtonGlyph => IsPlaying ? "■" : "▶";

    /// <summary>Tooltip of the button.</summary>
    public string PreviewTooltip { get; }

    [RelayCommand]
    private void TogglePreview()
    {
        if (IsPlaying)
        {
            _preview.Stop();
            IsPlaying = false;
            return;
        }

        if (SelectedOption == null)
            return;

        IsPlaying = _preview.Play(_fieldId, SelectedOption.Id);
    }
}
