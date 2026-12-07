using System.Numerics;
using Avalonia.Input;
using Avalonia.Threading;
using Nwn.Preview.Areas;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>Ctrl+mouse wheel scales the selection, with a live preview and one event when the gesture ends.</summary>
public partial class AreaViewportControl
{
    /// <summary>How much one wheel notch scales the selection.</summary>
    public const float ScalePerNotch = 1.05f;

    private const float MinimumInstanceScale = 0.1f;
    private const float MaximumInstanceScale = 10f;
    private static readonly TimeSpan ScaleGestureIdle = TimeSpan.FromMilliseconds(400);

    private Dictionary<InstanceMarker, InstanceMarker>? _scalePreview;
    private List<(InstanceMarker Marker, float BaseScale)>? _scaleTargets;
    private float _scaleFactor = 1f;
    private int _scaleGeneration;

    /// <summary>
    /// Raised once when a Ctrl+wheel scaling gesture ends (Ctrl released, or about 400 ms after the last
    /// notch): every scaled instance with the uniform scale to give it. The control never writes the
    /// document itself. The preview stays up until the host assigns a rebuilt <see cref="Scene"/>.
    /// </summary>
    public event Action<IReadOnlyList<InstanceScaleChange>>? SelectionScaled;

    /// <summary>
    /// Live during the gesture: the first selected instance's scale as previewed (for a readout such as
    /// "Scale 1.25"), then null when the gesture ends.
    /// </summary>
    public event Action<float?>? ScalePreviewChanged;

    private static bool CanScale(InstanceMarker marker) =>
        marker.Kind is InstanceMarkerKind.Placeable or InstanceMarkerKind.Creature && !marker.IsDoorTransition;

    private IReadOnlyList<InstanceMarker> ScalableSelection()
    {
        IEnumerable<InstanceMarker> selected = _selectedInstances.Count > 0
            ? _selectedInstances
            : _selectedInstance != null ? new[] { _selectedInstance } : Array.Empty<InstanceMarker>();
        return selected.Where(CanScale).ToArray();
    }

    /// <summary>The uniform scale a visual transform amounts to: the cube root of its volume factor.</summary>
    private static float UniformScaleOf(Matrix4x4 visualTransform)
    {
        var scale = (float)Math.Cbrt(Math.Abs(visualTransform.GetDeterminant()));
        return float.IsFinite(scale) && scale > 1e-6f ? scale : 1f;
    }

    private bool TryScaleSelectionWithWheel(PointerWheelEventArgs e)
    {
        var scaling = (e.KeyModifiers & KeyModifiers.Control) != 0 && Math.Abs(e.Delta.Y) > 1e-6;
        if (!scaling)
        {
            // A plain wheel notch means "zoom" and ends any scaling still waiting out its idle time.
            CommitScaleGesture();
            return false;
        }

        if (_scaleTargets == null)
        {
            var selection = ScalableSelection();
            if (selection.Count == 0)
                return false;

            _scaleTargets = selection.Select(marker => (marker, UniformScaleOf(marker.VisualTransform))).ToList();
            _scaleFactor = 1f;
        }

        var low = _scaleTargets.Max(target => MinimumInstanceScale / target.BaseScale);
        var high = _scaleTargets.Min(target => MaximumInstanceScale / target.BaseScale);
        var factor = _scaleFactor * (float)Math.Pow(ScalePerNotch, e.Delta.Y);
        _scaleFactor = low <= high ? Math.Clamp(factor, low, high) : factor;

        _scalePreview = _scaleTargets.ToDictionary(
            target => target.Marker,
            target => WithVisualTransform(target.Marker, Matrix4x4.CreateScale(_scaleFactor) * target.Marker.VisualTransform),
            ReferenceEqualityComparer.Instance as IEqualityComparer<InstanceMarker>);
        ScalePreviewChanged?.Invoke(_scaleTargets[0].BaseScale * _scaleFactor);
        RestartScaleTimer();
        RequestNextFrameRendering();
        e.Handled = true;
        return true;
    }

    // Each notch starts a fresh wait; only the wait that nothing superseded commits.
    private void RestartScaleTimer()
    {
        var generation = ++_scaleGeneration;
        _ = Task.Delay(ScaleGestureIdle).ContinueWith(_ => Dispatcher.UIThread.Post(() =>
        {
            if (generation == _scaleGeneration)
                CommitScaleGesture();
        }), TaskScheduler.Default);
    }

    /// <summary>Ends a scaling gesture, raising <see cref="SelectionScaled"/> once if it changed anything.</summary>
    private void CommitScaleGesture()
    {
        _scaleGeneration++;
        if (_scaleTargets is not { } targets)
            return;

        var factor = _scaleFactor;
        _scaleTargets = null;
        _scaleFactor = 1f;
        ScalePreviewChanged?.Invoke(null);

        if (MathF.Abs(factor - 1f) < 1e-4f)
        {
            ClearScalePreview();
            return;
        }

        SelectionScaled?.Invoke(targets.Select(target => new InstanceScaleChange(target.Marker, target.BaseScale * factor)).ToArray());
    }

    /// <summary>Drops the live scale preview, e.g. when the host declined the edit.</summary>
    public void ClearScalePreview()
    {
        if (_scalePreview == null)
            return;

        _scalePreview = null;
        RequestNextFrameRendering();
    }

    private static InstanceMarker WithVisualTransform(InstanceMarker source, Matrix4x4 visualTransform) => new()
    {
        Kind = source.Kind,
        ListIndex = source.ListIndex,
        TemplateResRef = source.TemplateResRef,
        Tag = source.Tag,
        Position = source.Position,
        Orientation = source.Orientation,
        VisualTransform = visualTransform,
        LayerColorIndices = source.LayerColorIndices,
        Geometry = source.Geometry,
        Model = source.Model,
        IsDoorTransition = source.IsDoorTransition,
        TintMapOverrides = source.TintMapOverrides,
        SoundMinDistance = source.SoundMinDistance,
        SoundMaxDistance = source.SoundMaxDistance,
        IsPositionalSound = source.IsPositionalSound
    };
}
