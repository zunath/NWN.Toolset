using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nwn.Authoring.Fields;

namespace Nwn.Toolset.Avalonia.Fields;

/// <summary>
/// One bit of an integer field, shown as a two-option segmented control ("Exterior | Interior").
/// Writing flips only that bit, so the other flags sharing the field are never disturbed.
/// </summary>
public partial class BitToggleFieldViewModel : FieldViewModel
{
    [NotifyPropertyChangedFor(nameof(IsOff))]
    [ObservableProperty]
    private bool _isOn;

    public BitToggleFieldViewModel(FieldDescriptor descriptor, EditorFieldContext context)
        : base(descriptor, context)
    {
        RefreshFromDocument();
    }

    /// <summary>Caption of the option that clears the bit.</summary>
    public string OffLabel => Descriptor.OffLabel ?? string.Empty;

    /// <summary>Caption of the option that sets the bit.</summary>
    public string OnLabel => Descriptor.OnLabel ?? string.Empty;

    /// <summary>True while the bit is clear; the segmented control highlights the matching option.</summary>
    public bool IsOff => !IsOn;

    public sealed override void RefreshFromDocument()
    {
        Context.IsRefreshing = true;
        IsOn = SchemaFieldAccessor.GetBit(Context.Document, Descriptor);
        Context.IsRefreshing = false;
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void SelectOff() => IsOn = false;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void SelectOn() => IsOn = true;

    private bool CanEdit() => !IsReadOnly;

    partial void OnIsOnChanged(bool value)
    {
        if (Context.IsRefreshing)
            return;

        if (!Context.RunEdit(Texts.Get(FieldStringId.ToggleField, Label),
                () => SchemaFieldAccessor.SetBit(Context.Document, Descriptor, value)))
            RefreshFromDocument();
    }
}
