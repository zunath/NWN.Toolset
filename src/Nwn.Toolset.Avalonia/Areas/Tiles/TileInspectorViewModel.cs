using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nwn.Authoring.Areas.Editing;
using Nwn.Toolset.Avalonia.Localization;

namespace Nwn.Toolset.Avalonia.Areas.Tiles;

/// <summary>
/// The tile inspector: the lights, animation loops, rotation, height and variant of the selected
/// tile(s) of an <see cref="AreaTileEditor"/>. Every control edits all selected cells; where the
/// cells disagree a control shows blank and nothing is written until the user changes it.
/// </summary>
/// <remarks>
/// The view model follows the editor's <see cref="AreaTileEditor.StateChanged"/>. After undo,
/// redo or any edit that bypasses the editor the host calls <see cref="Refresh"/>. Call
/// <see cref="Dispose"/> when the inspector's document closes.
/// </remarks>
public sealed partial class TileInspectorViewModel : ObservableObject, IDisposable
{
    private static readonly string[] RotationLabels = ["0", "90", "180", "270"];

    private readonly AreaTileEditor _editor;
    private readonly Func<int, string?>? _modelOf;
    private bool _refreshing;
    private int _selectedRotation = -1;
    private decimal? _heightValue;

    public TileInspectorTexts Texts { get; }

    /// <summary>Rotation segments (0, 90, 180, 270 degrees); the selected index is -1 while mixed.</summary>
    public IReadOnlyList<string> RotationOptions => RotationLabels;

    public string MixedValuesCaption => Texts.Get(TileInspectorStringId.MixedValues);
    public string RotationCaption => Texts.Get(TileInspectorStringId.Rotation);
    public string HeightCaption => Texts.Get(TileInspectorStringId.Height);
    public string VariantCaption => Texts.Get(TileInspectorStringId.Variant);
    public string PreviousVariantTip => Texts.Get(TileInspectorStringId.PreviousVariant);
    public string NextVariantTip => Texts.Get(TileInspectorStringId.NextVariant);
    public string LightingCaption => Texts.Get(TileInspectorStringId.Lighting);
    public string AnimationCaption => Texts.Get(TileInspectorStringId.Animation);

    /// <summary>The four light pickers in display order, for the view's list.</summary>
    public IReadOnlyList<TileLightSlotViewModel> LightSlots { get; }

    /// <summary>The three animation loop checkboxes in display order.</summary>
    public IReadOnlyList<TileAnimationLoopViewModel> AnimationLoops { get; }

    public TileLightSlotViewModel MainLight1 { get; }
    public TileLightSlotViewModel MainLight2 { get; }
    public TileLightSlotViewModel SourceLight1 { get; }
    public TileLightSlotViewModel SourceLight2 { get; }
    public TileAnimationLoopViewModel AnimationLoop1 { get; }
    public TileAnimationLoopViewModel AnimationLoop2 { get; }
    public TileAnimationLoopViewModel AnimationLoop3 { get; }

    [ObservableProperty]
    private bool _hasSelection;

    [ObservableProperty]
    private bool _isSingleTile;

    [ObservableProperty]
    private bool _hasMixedValues;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _positionText = string.Empty;

    [ObservableProperty]
    private string _modelText = string.Empty;

    [ObservableProperty]
    private string _variantText = string.Empty;

    [ObservableProperty]
    private bool _canStepVariant;

    public int SelectedRotation
    {
        get => _selectedRotation;
        set
        {
            if (!SetProperty(ref _selectedRotation, value) || _refreshing || value < 0)
                return;
            _editor.SetOrientation(value);
        }
    }

    /// <summary>The height level, or null (blank) while the selected tiles disagree.</summary>
    public decimal? HeightValue
    {
        get => _heightValue;
        set
        {
            if (!SetProperty(ref _heightValue, value) || _refreshing || value == null)
                return;
            _editor.SetHeight((int)Math.Round(value.Value));
        }
    }

    /// <param name="editor">The area's tile editor; its selected cells are what the inspector edits.</param>
    /// <param name="colors">Where the light colour choices come from.</param>
    /// <param name="modelOf">Optional: the model resref of a tile id, shown for a single selected tile.</param>
    /// <param name="texts">The inspector's captions; English when omitted.</param>
    public TileInspectorViewModel(
        AreaTileEditor editor,
        ITileLightColorSource colors,
        Func<int, string?>? modelOf = null,
        TileInspectorTexts? texts = null)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        ArgumentNullException.ThrowIfNull(colors);
        _modelOf = modelOf;
        Texts = texts ?? TileInspectorTexts.English;

        var options = colors.GetColors().Select(color => new TileLightOption(color)).ToArray();
        MainLight1 = new(Texts.Get(TileInspectorStringId.MainLight1), options, id => _editor.SetMainLight(1, id));
        MainLight2 = new(Texts.Get(TileInspectorStringId.MainLight2), options, id => _editor.SetMainLight(2, id));
        SourceLight1 = new(Texts.Get(TileInspectorStringId.SourceLight1), options, id => _editor.SetSourceLight(1, id));
        SourceLight2 = new(Texts.Get(TileInspectorStringId.SourceLight2), options, id => _editor.SetSourceLight(2, id));
        AnimationLoop1 = new(Texts.Get(TileInspectorStringId.AnimationLoop1), on => _editor.SetAnimationLoop(1, on));
        AnimationLoop2 = new(Texts.Get(TileInspectorStringId.AnimationLoop2), on => _editor.SetAnimationLoop(2, on));
        AnimationLoop3 = new(Texts.Get(TileInspectorStringId.AnimationLoop3), on => _editor.SetAnimationLoop(3, on));

        LightSlots = [MainLight1, MainLight2, SourceLight1, SourceLight2];
        AnimationLoops = [AnimationLoop1, AnimationLoop2, AnimationLoop3];

        _editor.StateChanged += Refresh;
        Refresh();
    }

    [RelayCommand]
    private void PreviousVariant() => _editor.StepVariant(-1);

    [RelayCommand]
    private void NextVariant() => _editor.StepVariant(1);

    /// <summary>Re-reads the selected cells; call after undo, redo or a scene edit.</summary>
    public void Refresh()
    {
        _refreshing = true;
        try
        {
            var cells = _editor.SelectedCells;
            var values = cells.Select(cell => _editor.ReadTileValues(cell.Column, cell.Row))
                .OfType<AreaTileValues>().ToArray();
            HasSelection = values.Length > 0;
            IsSingleTile = values.Length == 1;
            ShowHeader(cells, values);

            SelectedRotation = Common(values, v => v.Orientation) ?? -1;
            HeightValue = Common(values, v => v.HeightLevel);
            MainLight1.Show(Common(values, v => v.MainLight1));
            MainLight2.Show(Common(values, v => v.MainLight2));
            SourceLight1.Show(Common(values, v => v.SourceLight1));
            SourceLight2.Show(Common(values, v => v.SourceLight2));
            AnimationLoop1.Show(CommonFlag(values, v => v.AnimationLoop1));
            AnimationLoop2.Show(CommonFlag(values, v => v.AnimationLoop2));
            AnimationLoop3.Show(CommonFlag(values, v => v.AnimationLoop3));

            HasMixedValues = values.Length > 1 && (
                SelectedRotation < 0 || HeightValue == null || MainLight1.Selected == null ||
                MainLight2.Selected == null || SourceLight1.Selected == null || SourceLight2.Selected == null ||
                AnimationLoop1.IsOn == null || AnimationLoop2.IsOn == null || AnimationLoop3.IsOn == null);
            ShowVariants(cells);
        }
        finally
        {
            _refreshing = false;
        }
    }

    public void Dispose() => _editor.StateChanged -= Refresh;

    private void ShowHeader(IReadOnlyList<(int Column, int Row)> cells, AreaTileValues[] values)
    {
        if (values.Length == 0)
        {
            Title = Texts.Get(TileInspectorStringId.NoSelection);
            PositionText = string.Empty;
            ModelText = string.Empty;
            return;
        }
        if (values.Length > 1)
        {
            Title = Texts.Get(TileInspectorStringId.TilesSelected, values.Length.ToString(CultureInfo.CurrentCulture));
            PositionText = string.Empty;
            ModelText = string.Empty;
            return;
        }

        var cell = cells[^1];
        Title = Texts.Get(TileInspectorStringId.TileTitle, values[0].TileId.ToString(CultureInfo.CurrentCulture));
        PositionText = Texts.Get(TileInspectorStringId.Position,
            cell.Column.ToString(CultureInfo.CurrentCulture), cell.Row.ToString(CultureInfo.CurrentCulture));
        ModelText = _modelOf?.Invoke(values[0].TileId) ?? string.Empty;
    }

    private void ShowVariants(IReadOnlyList<(int Column, int Row)> cells)
    {
        var any = false;
        foreach (var cell in cells)
        {
            if (!_editor.GetVariants(cell.Column, cell.Row).HasAlternatives)
                continue;
            any = true;
            break;
        }
        CanStepVariant = any;
        if (!IsSingleTile)
        {
            VariantText = string.Empty;
            return;
        }

        var single = _editor.GetVariants(cells[^1].Column, cells[^1].Row);
        VariantText = single.CurrentIndex < 0
            ? Texts.Get(TileInspectorStringId.NoVariants)
            : Texts.Get(TileInspectorStringId.VariantOf,
                (single.CurrentIndex + 1).ToString(CultureInfo.CurrentCulture),
                single.Candidates.Count.ToString(CultureInfo.CurrentCulture));
    }

    private static T? Common<T>(AreaTileValues[] values, Func<AreaTileValues, T> read) where T : struct
    {
        if (values.Length == 0)
            return null;
        var first = read(values[0]);
        return values.All(value => EqualityComparer<T>.Default.Equals(read(value), first)) ? first : null;
    }

    private static bool? CommonFlag(AreaTileValues[] values, Func<AreaTileValues, bool> read) => Common(values, read);
}
