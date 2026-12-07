using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Nwn.Authoring.Areas.Placement;
using Nwn.Authoring.Documents.NimGff;

namespace Nwn.Toolset.Avalonia.Areas;

// Facing angle loading, and the visual transform (scale, rotate, translate) of the selected
// instance. Concrete members only: hosts implement IAreaInstanceDetailFormState, which must not grow.
public partial class AreaInstanceDetailState
{
    private readonly double[] _transformValues = DefaultTransformValues();
    private bool _isScaleLocked = true;
    private bool _transformExpanded;
    private bool _hasCustomTransform;
    private RelayCommand? _resetTransformCommand;

    /// <summary>Whether the selected kind carries a visual transform at all.</summary>
    public bool SupportsVisualTransform => InstanceVisualTransform.Supports(_type);

    /// <summary>True while any transform component differs from the default.</summary>
    public bool HasCustomTransform
    {
        get => _hasCustomTransform;
        private set
        {
            if (SetProperty(ref _hasCustomTransform, value))
                _resetTransformCommand?.NotifyCanExecuteChanged();
        }
    }

    /// <summary>
    /// Whether the scale is edited as one value for all three axes. Presentation only; a selection
    /// whose axes differ starts unlocked so no axis is silently flattened.
    /// </summary>
    public bool IsScaleLocked
    {
        get => _isScaleLocked;
        set => SetProperty(ref _isScaleLocked, value);
    }

    /// <summary>
    /// Whether the transform group is open. Reset to "open when something is customized" each time a
    /// different instance is selected, so a plain placement keeps its form short.
    /// </summary>
    public bool TransformExpanded
    {
        get => _transformExpanded;
        set => SetProperty(ref _transformExpanded, value);
    }

    /// <summary>Returns the transform to the default; disabled when it already is.</summary>
    public ICommand ResetTransformCommand =>
        _resetTransformCommand ??= new RelayCommand(ResetTransform, () => HasCustomTransform);

    /// <summary>The scale shared by all axes; reads the X axis, writes all three.</summary>
    public double DetailUniformScale
    {
        get => _transformValues[(int)InstanceVisualTransformComponent.ScaleX];
        set
        {
            if (AllScalesEqual(value))
                return;

            if (_loading)
            {
                SetAllScales(value);
                return;
            }

            if (!IsFiniteSingle(value) || value <= 0 ||
                !TryApply(_editDescriptions.Transform, instance => InstanceVisualTransform.SetUniformScale(instance, value)))
            {
                ReloadFromDocument();
                return;
            }

            SetAllScales(value);
            RefreshCustomTransform();
            RaiseEditApplied();
        }
    }

    /// <summary>Scale along X.</summary>
    public double DetailScaleX
    {
        get => Component(InstanceVisualTransformComponent.ScaleX);
        set => SetComponent(InstanceVisualTransformComponent.ScaleX, value);
    }

    /// <summary>Scale along Y.</summary>
    public double DetailScaleY
    {
        get => Component(InstanceVisualTransformComponent.ScaleY);
        set => SetComponent(InstanceVisualTransformComponent.ScaleY, value);
    }

    /// <summary>Scale along Z.</summary>
    public double DetailScaleZ
    {
        get => Component(InstanceVisualTransformComponent.ScaleZ);
        set => SetComponent(InstanceVisualTransformComponent.ScaleZ, value);
    }

    /// <summary>Rotation about X, degrees.</summary>
    public double DetailRotateX
    {
        get => Component(InstanceVisualTransformComponent.RotateX);
        set => SetComponent(InstanceVisualTransformComponent.RotateX, value);
    }

    /// <summary>Rotation about Y, degrees.</summary>
    public double DetailRotateY
    {
        get => Component(InstanceVisualTransformComponent.RotateY);
        set => SetComponent(InstanceVisualTransformComponent.RotateY, value);
    }

    /// <summary>Rotation about Z, degrees.</summary>
    public double DetailRotateZ
    {
        get => Component(InstanceVisualTransformComponent.RotateZ);
        set => SetComponent(InstanceVisualTransformComponent.RotateZ, value);
    }

    /// <summary>Offset along X.</summary>
    public double DetailTranslateX
    {
        get => Component(InstanceVisualTransformComponent.TranslateX);
        set => SetComponent(InstanceVisualTransformComponent.TranslateX, value);
    }

    /// <summary>Offset along Y.</summary>
    public double DetailTranslateY
    {
        get => Component(InstanceVisualTransformComponent.TranslateY);
        set => SetComponent(InstanceVisualTransformComponent.TranslateY, value);
    }

    /// <summary>Offset along Z.</summary>
    public double DetailTranslateZ
    {
        get => Component(InstanceVisualTransformComponent.TranslateZ);
        set => SetComponent(InstanceVisualTransformComponent.TranslateZ, value);
    }

    private static double[] DefaultTransformValues()
    {
        var defaults = InstanceVisualTransformValues.Default;
        return Enum.GetValues<InstanceVisualTransformComponent>().Select(defaults.Get).ToArray();
    }

    private double Component(InstanceVisualTransformComponent component) => _transformValues[(int)component];

    private void SetComponent(
        InstanceVisualTransformComponent component, double value, [CallerMemberName] string? propertyName = null) =>
        SetTransformValue(
            ref _transformValues[(int)component], value, () => ApplyComponent(component), propertyName,
            displayDecimals: 3);

    private bool ApplyComponent(InstanceVisualTransformComponent component)
    {
        var value = _transformValues[(int)component];
        var isScale = component <= InstanceVisualTransformComponent.ScaleZ;
        if (!IsFiniteSingle(value) || (isScale && value <= 0))
            return false;

        var applied = TryApply(_editDescriptions.Transform, instance =>
            InstanceVisualTransform.SetComponent(instance, component, value));
        if (applied)
            RefreshCustomTransform();
        return applied;
    }

    private bool AllScalesEqual(double value) =>
        Component(InstanceVisualTransformComponent.ScaleX).Equals(value) &&
        Component(InstanceVisualTransformComponent.ScaleY).Equals(value) &&
        Component(InstanceVisualTransformComponent.ScaleZ).Equals(value);

    private void SetAllScales(double value)
    {
        _transformValues[(int)InstanceVisualTransformComponent.ScaleX] = value;
        _transformValues[(int)InstanceVisualTransformComponent.ScaleY] = value;
        _transformValues[(int)InstanceVisualTransformComponent.ScaleZ] = value;
        OnPropertyChanged(nameof(DetailUniformScale));
        OnPropertyChanged(nameof(DetailScaleX));
        OnPropertyChanged(nameof(DetailScaleY));
        OnPropertyChanged(nameof(DetailScaleZ));
    }

    private void RefreshCustomTransform() =>
        HasCustomTransform = _currentInstance is { } instance && SupportsVisualTransform &&
                             !InstanceVisualTransform.IsDefault(instance);

    private void ResetTransform()
    {
        if (_currentInstance == null)
            return;

        var applied = TryApply(_editDescriptions.Transform, InstanceVisualTransform.Reset);
        ReloadFromDocument();
        if (applied)
            RaiseEditApplied();
    }

    private void RaiseEditApplied() => EditApplied?.Invoke();

    /// <summary>Loads the values that are not part of the original form: heading angle and transform.</summary>
    private void LoadExtendedValues(JsonGffStruct instance)
    {
        SetDetailFacingDegrees(InstanceFieldMap.GetFacingDegrees(_type, instance));

        var values = SupportsVisualTransform
            ? InstanceVisualTransform.Read(instance)
            : InstanceVisualTransformValues.Default;
        SetComponentProperty(InstanceVisualTransformComponent.ScaleX, values.ScaleX, nameof(DetailScaleX));
        SetComponentProperty(InstanceVisualTransformComponent.ScaleY, values.ScaleY, nameof(DetailScaleY));
        SetComponentProperty(InstanceVisualTransformComponent.ScaleZ, values.ScaleZ, nameof(DetailScaleZ));
        SetComponentProperty(InstanceVisualTransformComponent.RotateX, values.RotateX, nameof(DetailRotateX));
        SetComponentProperty(InstanceVisualTransformComponent.RotateY, values.RotateY, nameof(DetailRotateY));
        SetComponentProperty(InstanceVisualTransformComponent.RotateZ, values.RotateZ, nameof(DetailRotateZ));
        SetComponentProperty(InstanceVisualTransformComponent.TranslateX, values.TranslateX, nameof(DetailTranslateX));
        SetComponentProperty(InstanceVisualTransformComponent.TranslateY, values.TranslateY, nameof(DetailTranslateY));
        SetComponentProperty(InstanceVisualTransformComponent.TranslateZ, values.TranslateZ, nameof(DetailTranslateZ));
        OnPropertyChanged(nameof(DetailUniformScale));
        RefreshCustomTransform();
    }

    private void ClearExtendedValues()
    {
        SetDetailFacingDegrees(0);
        var defaults = InstanceVisualTransformValues.Default;
        foreach (var component in Enum.GetValues<InstanceVisualTransformComponent>())
            SetComponentProperty(component, defaults.Get(component), "Detail" + component);

        OnPropertyChanged(nameof(DetailUniformScale));
        HasCustomTransform = false;
    }

    private void SetComponentProperty(InstanceVisualTransformComponent component, double value, string propertyName) =>
        SetProperty(ref _transformValues[(int)component], value, propertyName);

    /// <summary>Per-selection presentation: open the group and lock the scale only when that fits the instance.</summary>
    private void ResetTransformPresentation()
    {
        TransformExpanded = HasCustomTransform;
        IsScaleLocked = AllScalesEqual(Component(InstanceVisualTransformComponent.ScaleX));
    }
}
