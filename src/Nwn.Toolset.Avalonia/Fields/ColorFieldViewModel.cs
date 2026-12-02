using System.Globalization;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Nwn.Authoring.Fields;

namespace Nwn.Toolset.Avalonia.Fields;

/// <summary>
/// A colour stored as a packed dword (0x00BBGGRR, red in the low byte - the engine's area light and
/// fog colours), edited as a swatch, a colour picker and #RRGGBB text.
/// </summary>
/// <remarks>
/// Hex text writes as soon as it reads as a whole colour. The picker writes once the colour has
/// stopped changing for a moment, and again when its flyout closes, so dragging across the spectrum
/// leaves a few undo steps rather than one per pointer move while the scene still follows along.
/// </remarks>
public partial class ColorFieldViewModel : FieldViewModel
{
    /// <summary>How long the picker's colour must hold still before it is written.</summary>
    public static readonly TimeSpan PickerCommitDelay = TimeSpan.FromMilliseconds(250);

    private DispatcherTimer? _pickerTimer;
    private bool _applying;

    /// <summary>The stored colour.</summary>
    [ObservableProperty]
    private Color _color;

    /// <summary>The colour as #RRGGBB text; may hold a partly typed value.</summary>
    [ObservableProperty]
    private string _hex = string.Empty;

    /// <summary>Whether <see cref="Hex"/> holds text that does not read as a colour.</summary>
    [ObservableProperty]
    private bool _isHexInvalid;

    /// <summary>The picker's colour, written after <see cref="PickerCommitDelay"/>.</summary>
    [ObservableProperty]
    private Color _pickerColor;

    public ColorFieldViewModel(FieldDescriptor descriptor, EditorFieldContext context)
        : base(descriptor, context)
    {
        RefreshFromDocument();
    }

    /// <summary>The stored colour as a brush for the swatch.</summary>
    public IBrush Brush => new SolidColorBrush(Color);

    /// <summary>The stored packed value, 0x00BBGGRR.</summary>
    public uint PackedValue => Pack(Color);

    public sealed override void RefreshFromDocument()
    {
        StopPickerTimer();
        Context.IsRefreshing = true;
        try
        {
            Show(Unpack((uint)SchemaFieldAccessor.GetInteger(Context.Document, Descriptor)));
        }
        finally
        {
            Context.IsRefreshing = false;
        }
    }

    /// <summary>Writes the picker's colour now if it has not been written yet.</summary>
    public void CommitPickerColor()
    {
        StopPickerTimer();
        if (PickerColor != Color)
            Commit(PickerColor);
    }

    /// <summary>Reads #RRGGBB or RRGGBB text; false for anything else.</summary>
    public static bool TryParseHex(string? text, out Color color)
    {
        color = default;
        var digits = text?.Trim() ?? string.Empty;
        if (digits.StartsWith('#'))
            digits = digits[1..];
        if (digits.Length != 6 ||
            !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
            return false;

        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    /// <summary>The colour as #RRGGBB.</summary>
    public static string FormatHex(Color color) =>
        string.Create(CultureInfo.InvariantCulture, $"#{color.R:X2}{color.G:X2}{color.B:X2}");

    /// <summary>Packs a colour the engine's way: 0x00BBGGRR.</summary>
    public static uint Pack(Color color) => color.R | ((uint)color.G << 8) | ((uint)color.B << 16);

    /// <summary>Unpacks an engine colour (0x00BBGGRR); the high byte is ignored.</summary>
    public static Color Unpack(uint packed) =>
        Color.FromRgb((byte)packed, (byte)(packed >> 8), (byte)(packed >> 16));

    partial void OnColorChanged(Color value)
    {
        OnPropertyChanged(nameof(Brush));
        OnPropertyChanged(nameof(PackedValue));
    }

    partial void OnHexChanged(string value)
    {
        if (_applying)
            return;

        if (!TryParseHex(value, out var parsed))
        {
            IsHexInvalid = !string.IsNullOrWhiteSpace(value);
            return;
        }

        IsHexInvalid = false;
        if (parsed != Color)
            Commit(parsed, keepHexText: true);
    }

    partial void OnPickerColorChanged(Color value)
    {
        if (_applying || IsReadOnly)
            return;

        // Only the colour itself is stored; the picker's alpha is not part of the field.
        var opaque = Color.FromRgb(value.R, value.G, value.B);
        if (opaque == Color)
        {
            StopPickerTimer();
            return;
        }

        _pickerTimer ??= CreatePickerTimer();
        _pickerTimer.Stop();
        _pickerTimer.Start();
    }

    private DispatcherTimer CreatePickerTimer()
    {
        var timer = new DispatcherTimer { Interval = PickerCommitDelay };
        timer.Tick += (_, _) => CommitPickerColor();
        return timer;
    }

    private void StopPickerTimer() => _pickerTimer?.Stop();

    private void Commit(Color value, bool keepHexText = false)
    {
        if (IsReadOnly || Context.IsRefreshing)
            return;

        var opaque = Color.FromRgb(value.R, value.G, value.B);
        var packed = Pack(opaque);
        if (Context.RunEdit(Texts.Get(FieldStringId.ChangeField, Label),
                () => SchemaFieldAccessor.SetInteger(Context.Document, Descriptor, packed)))
            Show(opaque, keepHexText);
        else
            RefreshFromDocument();
    }

    /// <summary>
    /// Shows <paramref name="value"/> in every presentation without writing it. Text the builder
    /// is typing is left as typed when it already reads as this colour.
    /// </summary>
    private void Show(Color value, bool keepHexText = false)
    {
        _applying = true;
        try
        {
            Color = value;
            PickerColor = value;
            if (!keepHexText)
                Hex = FormatHex(value);
            IsHexInvalid = false;
        }
        finally
        {
            _applying = false;
        }
    }
}
