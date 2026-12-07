using CommunityToolkit.Mvvm.ComponentModel;
using Nwn.Authoring.Fields;

namespace Nwn.Toolset.Avalonia.Fields;

/// <summary>
/// A bounded integer edited with a slider and a compact number box that share one value.
/// </summary>
/// <remarks>
/// Dragging the slider moves the value many times a second. The shown value follows at once, but the
/// document is written once the value has held still for <see cref="CommitDelay"/>, so a drag leaves
/// one undo step instead of a hundred. <see cref="CommitPending"/> writes immediately.
/// </remarks>
public partial class SliderFieldViewModel : FieldViewModel
{
    /// <summary>How long the value must hold still before it is written.</summary>
    public static readonly TimeSpan CommitDelay = TimeSpan.FromMilliseconds(250);

    private DispatcherTimerHandle? _timer;
    private long _value;
    private bool _pending;

    public SliderFieldViewModel(FieldDescriptor descriptor, EditorFieldContext context)
        : base(descriptor, context)
    {
        RefreshFromDocument();
    }

    /// <summary>Lowest value the field accepts.</summary>
    public long Minimum => Descriptor.Minimum ?? 0;

    /// <summary>Highest value the field accepts.</summary>
    public long Maximum => Descriptor.Maximum ?? 100;

    /// <summary>Text after the number, such as "%"; empty when the descriptor has none.</summary>
    public string Suffix => Descriptor.Suffix ?? string.Empty;

    /// <summary>The shown value, always inside <see cref="Minimum"/> and <see cref="Maximum"/>.</summary>
    public long Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Maximum);
            if (!SetProperty(ref _value, clamped))
            {
                // A box showing an out-of-range number must snap back to the stored one.
                if (clamped != value)
                    OnPropertyChanged(nameof(Value));
                return;
            }

            if (Context.IsRefreshing || IsReadOnly)
                return;

            _pending = true;
            _timer ??= new DispatcherTimerHandle(CommitDelay, CommitPending);
            _timer.Restart();
        }
    }

    public sealed override void RefreshFromDocument()
    {
        _timer?.Stop();
        _pending = false;
        Context.IsRefreshing = true;
        try
        {
            Value = SchemaFieldAccessor.GetInteger(Context.Document, Descriptor);
        }
        finally
        {
            Context.IsRefreshing = false;
        }
    }

    /// <summary>Writes the shown value now if it has not been written yet.</summary>
    public void CommitPending()
    {
        _timer?.Stop();
        if (!_pending)
            return;

        _pending = false;
        var value = _value;
        if (!Context.RunEdit(Texts.Get(FieldStringId.ChangeField, Label),
                () => SchemaFieldAccessor.SetInteger(Context.Document, Descriptor, value)))
            RefreshFromDocument();
    }
}
