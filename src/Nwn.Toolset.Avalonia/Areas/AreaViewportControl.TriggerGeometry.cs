using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Input;
using Nwn.Preview.Areas;

namespace Nwn.Toolset.Avalonia.Areas;

/// <summary>
/// Trigger polygon editing: vertex handles on the selected trigger, and a draw mode for new ones.
/// </summary>
/// <remarks>
/// Everything here works on world-space points (the marker's draped <see cref="InstanceMarker.Geometry"/>)
/// and raises local offsets, because that is what the host stores. Hit-testing is in screen pixels so a
/// handle is as easy to grab at any zoom.
/// </remarks>
public partial class AreaViewportControl
{
    private const double TriggerVertexGrabPixels = 10;
    private const double TriggerEdgeGrabPixels = 7;
    private const double DoubleClickSeconds = 0.4;
    private const double DoubleClickPixels = 6;

    // A live copy of the selected trigger's polygon while a vertex is dragged, kept after release until
    // the host replaces the scene so the outline does not snap back while the edit is rebuilt.
    private Vector3[]? _triggerPreview;
    private InstanceMarker? _triggerPreviewOwner;
    private int _triggerDragVertex = -1;
    private bool _triggerDragCancelled;
    private int _triggerHoverVertex = -1;

    private bool _triggerDrawActive;
    private string? _triggerDrawBlueprint;
    private readonly List<Vector3> _triggerDrawPoints = new();
    private Vector3? _triggerDrawCursor;

    private long _lastPressTicks;
    private Point _lastPressPoint;
    private AreaViewportEditHint _announcedEditHint;

    private static readonly Vector3 TriggerEditOutlineColor = new(0.95f, 0.72f, 0.25f);
    private static readonly Vector3 TriggerHandleColor = new(0.99f, 0.93f, 0.45f);
    private static readonly Vector3 TriggerHandleHotColor = new(1f, 1f, 1f);

    /// <summary>Raised once when a vertex drag ends, a vertex is added, or a vertex is removed.</summary>
    public event Action<TriggerGeometryEdit>? TriggerGeometryEdited;

    /// <summary>Raised when a polygon started with <see cref="BeginTriggerDraw"/> is finished with at least three points.</summary>
    public event Action<TriggerDrawResult>? TriggerPolygonDrawn;

    /// <summary>Raised when trigger drawing ends without a polygon (Escape, or the draw was replaced).</summary>
    public event Action? TriggerDrawCancelled;

    /// <summary>Raised when <see cref="EditHint"/> changes, for a host showing the matching keyboard hint.</summary>
    public event Action? EditHintChanged;

    /// <summary>True while a trigger polygon is being drawn.</summary>
    public bool IsTriggerDrawActive => _triggerDrawActive;

    /// <summary>Which extra editing gestures are on offer right now.</summary>
    public AreaViewportEditHint EditHint =>
        _triggerDrawActive ? AreaViewportEditHint.DrawTrigger
        : TriggerEditTarget() != null ? AreaViewportEditHint.TriggerVertices
        : ScalableSelection().Count > 0 ? AreaViewportEditHint.ScaleSelection
        : AreaViewportEditHint.None;

    /// <summary>
    /// Starts drawing a new trigger polygon. Each left click adds a ground-picked point with a rubber
    /// band to the cursor; Enter, a double-click, or clicking the first point finishes (three or more
    /// points) and raises <see cref="TriggerPolygonDrawn"/>; Escape cancels. Ctrl snaps points like a move.
    /// </summary>
    /// <param name="blueprint">An opaque value handed back in the result, usually the trigger blueprint's resref.</param>
    public void BeginTriggerDraw(string? blueprint = null)
    {
        CancelPlacement();
        CancelTilePlacement();
        if (_triggerDrawActive)
            TriggerDrawCancelled?.Invoke();

        ClearTriggerPreview();
        _triggerDrawActive = true;
        _triggerDrawBlueprint = blueprint;
        _triggerDrawPoints.Clear();
        _triggerDrawCursor = null;
        NotifyEditHint();
        RequestNextFrameRendering();
    }

    /// <summary>Abandons a polygon being drawn, if any.</summary>
    public void CancelTriggerDraw()
    {
        if (!_triggerDrawActive)
            return;

        EndTriggerDraw();
        TriggerDrawCancelled?.Invoke();
    }

    private void EndTriggerDraw()
    {
        _triggerDrawActive = false;
        _triggerDrawBlueprint = null;
        _triggerDrawPoints.Clear();
        _triggerDrawCursor = null;
        NotifyEditHint();
        RequestNextFrameRendering();
    }

    private void NotifyEditHint()
    {
        var hint = EditHint;
        if (hint == _announcedEditHint)
            return;

        _announcedEditHint = hint;
        EditHintChanged?.Invoke();
    }

    /// <summary>Drops live edit previews once the host has put a rebuilt scene on screen.</summary>
    private void OnSceneReplacedForEditing()
    {
        ClearTriggerPreview();
        ClearScalePreview();
    }

    private void ClearTriggerPreview()
    {
        _triggerPreview = null;
        _triggerPreviewOwner = null;
        _triggerDragVertex = -1;
    }

    /// <summary>The one selected trigger whose vertices can be edited, or null.</summary>
    private InstanceMarker? TriggerEditTarget()
    {
        if (_triggerDrawActive || _selectedInstances.Count > 1)
            return null;

        var selected = _selectedInstance ?? (_selectedInstances.Count == 1 ? _selectedInstances[0] : null);
        return selected is { Kind: InstanceMarkerKind.Trigger, Geometry.Count: >= 3 } ? selected : null;
    }

    private Vector3[] CurrentTriggerPoints(InstanceMarker target) =>
        _triggerPreview != null && ReferenceEquals(_triggerPreviewOwner, target)
            ? _triggerPreview
            : target.Geometry!.ToArray();

    private Vector2? ProjectToScreen(Vector3 world)
    {
        if (_viewportWidth <= 0 || _viewportHeight <= 0)
            return null;

        var clip = Vector4.Transform(new Vector4(world, 1f), _lastView * _lastProjection);
        return clip.W <= 0f
            ? null
            : new Vector2((clip.X / clip.W + 1f) * _viewportWidth / 2f, (1f - clip.Y / clip.W) * _viewportHeight / 2f);
    }

    private int HitTriggerVertex(Vector3[] points, Point pos)
    {
        var best = -1;
        var bestDistance = TriggerVertexGrabPixels;
        for (var i = 0; i < points.Length; i++)
        {
            if (ProjectToScreen(points[i]) is not { } screen)
                continue;

            var distance = Math.Sqrt(Math.Pow(screen.X - pos.X, 2) + Math.Pow(screen.Y - pos.Y, 2));
            if (distance <= bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>The edge nearest the cursor within grabbing distance: its start vertex and where along it (0..1).</summary>
    private (int Index, float T)? HitTriggerEdge(Vector3[] points, Point pos)
    {
        (int Index, float T)? best = null;
        var bestDistance = TriggerEdgeGrabPixels;
        var cursor = new Vector2((float)pos.X, (float)pos.Y);
        for (var i = 0; i < points.Length; i++)
        {
            if (ProjectToScreen(points[i]) is not { } a || ProjectToScreen(points[(i + 1) % points.Length]) is not { } b)
                continue;

            var edge = b - a;
            var length = edge.LengthSquared();
            var t = length < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(cursor - a, edge) / length, 0f, 1f);
            var distance = Vector2.Distance(cursor, a + edge * t);
            if (distance <= bestDistance)
            {
                best = (i, t);
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>The ground point under the cursor (walkmesh, else the flat plane at <paramref name="fallbackZ"/>), grid-snapped when asked.</summary>
    private Vector3? PickGroundPoint(Point pos, float fallbackZ, bool snap)
    {
        if (TryBuildRay(pos) is not { } ray)
            return null;

        var scene = Scene;
        var ground = scene != null ? AreaWalkmesh.RaycastGround(ray, scene) : null;
        if ((ground ?? AreaManipulation.IntersectRayWithHorizontalPlane(ray, fallbackZ)) is not { } hit)
            return null;

        var point = snap ? AreaManipulation.SnapToGridXy(hit, AreaManipulation.DefaultGridSnapMeters) : hit;
        return ground != null ? point : new Vector3(point.X, point.Y, fallbackZ);
    }

    private bool IsDoublePress(Point pos)
    {
        var now = Stopwatch.GetTimestamp();
        var seconds = (now - _lastPressTicks) / (double)Stopwatch.Frequency;
        var near = Math.Abs(pos.X - _lastPressPoint.X) <= DoubleClickPixels &&
                   Math.Abs(pos.Y - _lastPressPoint.Y) <= DoubleClickPixels;
        var isDouble = _lastPressTicks != 0 && seconds <= DoubleClickSeconds && near;
        // A press that completed a double-click starts no new one, so a triple click is not two.
        _lastPressTicks = isDouble ? 0 : now;
        _lastPressPoint = pos;
        return isDouble;
    }

    private TriggerGeometryEdit MakeEdit(InstanceMarker owner, IReadOnlyList<Vector3> worldPoints,
        TriggerGeometryEditKind kind) =>
        new(owner, worldPoints.Select(point => point - owner.Position).ToArray(), kind);

    /// <summary>Handles a press that belongs to trigger editing or drawing. Returns true when it consumed the press.</summary>
    private bool TryHandleTriggerPress(PointerPressedEventArgs e, PointerPointProperties props, Point pos, bool ctrl)
    {
        if (_triggerDrawActive)
        {
            if (props.IsRightButtonPressed)
            {
                SuppressContextMenu = true;
                if (_triggerDrawPoints.Count > 0)
                    _triggerDrawPoints.RemoveAt(_triggerDrawPoints.Count - 1);
                else
                    CancelTriggerDraw();
                RequestNextFrameRendering();
                e.Handled = true;
                return true;
            }

            if (!props.IsLeftButtonPressed)
                return false;

            Focus();
            HandleDrawClick(pos, ctrl, IsDoublePress(pos));
            e.Handled = true;
            return true;
        }

        if (TriggerEditTarget() is not { } target)
            return false;

        var points = CurrentTriggerPoints(target);
        var vertex = HitTriggerVertex(points, pos);
        if (props.IsRightButtonPressed)
        {
            if (vertex < 0)
                return false;

            SuppressContextMenu = true;
            RemoveTriggerVertex(target, points, vertex);
            e.Handled = true;
            return true;
        }

        if (!props.IsLeftButtonPressed)
            return false;

        if (vertex >= 0)
        {
            _dragMode = DragMode.TriggerVertex;
            _triggerDragVertex = vertex;
            _triggerDragCancelled = false;
            _triggerPreview = (Vector3[])points.Clone();
            _triggerPreviewOwner = target;
            _lastPointerPos = pos;
            _pressStartPos = pos;
            _isClickCandidate = false;
            Focus();
            e.Pointer.Capture(this);
            e.Handled = true;
            RequestNextFrameRendering();
            return true;
        }

        if (HitTriggerEdge(points, pos) is { } edge)
        {
            // An edge press never falls through to picking: a click on the selected trigger's own outline
            // would otherwise deselect it half way through a double-click.
            if (IsDoublePress(pos))
                InsertTriggerVertex(target, points, edge.Index, edge.T);
            Focus();
            e.Handled = true;
            return true;
        }

        return false;
    }

    private void InsertTriggerVertex(InstanceMarker target, Vector3[] points, int edgeStart, float t)
    {
        var a = points[edgeStart];
        var b = points[(edgeStart + 1) % points.Length];
        var inserted = new List<Vector3>(points);
        inserted.Insert(edgeStart + 1, Vector3.Lerp(a, b, t));
        CommitTriggerEdit(target, inserted.ToArray(), TriggerGeometryEditKind.VertexInserted);
    }

    private void RemoveTriggerVertex(InstanceMarker target, Vector3[] points, int index)
    {
        if (points.Length <= 3)
            return;

        var remaining = new List<Vector3>(points);
        remaining.RemoveAt(index);
        _triggerHoverVertex = -1;
        CommitTriggerEdit(target, remaining.ToArray(), TriggerGeometryEditKind.VertexRemoved);
    }

    private void CommitTriggerEdit(InstanceMarker target, Vector3[] points, TriggerGeometryEditKind kind)
    {
        _triggerPreview = points;
        _triggerPreviewOwner = target;
        RequestNextFrameRendering();
        TriggerGeometryEdited?.Invoke(MakeEdit(target, points, kind));
    }

    private void HandleDrawClick(Point pos, bool snap, bool isDouble)
    {
        var count = _triggerDrawPoints.Count;
        if (count >= 3)
        {
            var nearFirst = ProjectToScreen(_triggerDrawPoints[0]) is { } first &&
                            Math.Sqrt(Math.Pow(first.X - pos.X, 2) + Math.Pow(first.Y - pos.Y, 2)) <= TriggerVertexGrabPixels;
            if (isDouble || nearFirst)
            {
                FinishTriggerDraw();
                return;
            }
        }

        if (PickGroundPoint(pos, _triggerDrawPoints.Count > 0 ? _triggerDrawPoints[^1].Z : 0f, snap) is not { } point)
            return;

        // The first press of a double-click already placed this point; do not stack a second one on it.
        if (count > 0 && Vector2.Distance(new Vector2(point.X, point.Y),
                new Vector2(_triggerDrawPoints[^1].X, _triggerDrawPoints[^1].Y)) < 0.01f)
            return;

        _triggerDrawPoints.Add(point);
        _triggerDrawCursor = point;
        RequestNextFrameRendering();
    }

    private void FinishTriggerDraw()
    {
        if (_triggerDrawPoints.Count < 3)
            return;

        var result = new TriggerDrawResult(_triggerDrawBlueprint, _triggerDrawPoints.ToArray());
        EndTriggerDraw();
        TriggerPolygonDrawn?.Invoke(result);
    }

    /// <summary>Tracks the cursor for the rubber band, the hovered vertex and a vertex drag. Returns true while a vertex drag owns the pointer.</summary>
    private bool HandleTriggerPointerMoved(Point pos, bool ctrl)
    {
        if (_dragMode == DragMode.TriggerVertex)
        {
            if (!_triggerDragCancelled && _triggerPreview != null && _triggerDragVertex >= 0 &&
                PickGroundPoint(pos, _triggerPreview[_triggerDragVertex].Z, ctrl) is { } point)
                _triggerPreview[_triggerDragVertex] = point;
            RequestNextFrameRendering();
            return true;
        }

        if (_triggerDrawActive)
        {
            _triggerDrawCursor = PickGroundPoint(pos, _triggerDrawPoints.Count > 0 ? _triggerDrawPoints[^1].Z : 0f, ctrl);
            RequestNextFrameRendering();
            return false;
        }

        var hover = TriggerEditTarget() is { } target ? HitTriggerVertex(CurrentTriggerPoints(target), pos) : -1;
        if (hover != _triggerHoverVertex)
        {
            _triggerHoverVertex = hover;
            RequestNextFrameRendering();
        }

        return false;
    }

    private void CommitTriggerVertexDrag()
    {
        var owner = _triggerPreviewOwner;
        var points = _triggerPreview;
        var index = _triggerDragVertex;
        var cancelled = _triggerDragCancelled;

        _dragMode = DragMode.None;
        _triggerDragVertex = -1;
        _triggerDragCancelled = false;
        RequestNextFrameRendering();

        if (owner?.Geometry == null || points == null || cancelled || index < 0 || index >= owner.Geometry.Count ||
            Vector3.Distance(points[index], owner.Geometry[index]) < 1e-4f)
        {
            ClearTriggerPreview();
            return;
        }

        TriggerGeometryEdited?.Invoke(MakeEdit(owner, points, TriggerGeometryEditKind.VertexMoved));
    }

    /// <summary>Escape, Enter and Delete while editing or drawing a trigger. Returns true when the key was used.</summary>
    private bool HandleTriggerKey(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_dragMode == DragMode.TriggerVertex)
            {
                _triggerDragCancelled = true;
                _triggerPreview = null;
                RequestNextFrameRendering();
                e.Handled = true;
                return true;
            }

            if (_triggerDrawActive)
            {
                CancelTriggerDraw();
                e.Handled = true;
                return true;
            }

            return false;
        }

        if (_triggerDrawActive && e.Key is Key.Enter or Key.Return)
        {
            FinishTriggerDraw();
            e.Handled = true;
            return true;
        }

        if (e.Key == Key.Delete && _triggerHoverVertex >= 0 && TriggerEditTarget() is { } target)
        {
            var points = CurrentTriggerPoints(target);
            if (_triggerHoverVertex < points.Length)
            {
                RemoveTriggerVertex(target, points, _triggerHoverVertex);
                e.Handled = true;
                return true;
            }
        }

        return false;
    }

    /// <summary>Draws the selected trigger's outline and vertex handles, or the polygon being drawn.</summary>
    private void DrawTriggerEditing()
    {
        if (_gl == null)
            return;

        var scene = Scene;
        IReadOnlyList<Vector3> outline;
        bool closed;
        if (_triggerDrawActive)
        {
            if (_triggerDrawPoints.Count == 0 && _triggerDrawCursor == null)
                return;

            var drawn = new List<Vector3>(_triggerDrawPoints);
            if (_triggerDrawCursor is { } cursor)
                drawn.Add(cursor);
            outline = drawn;
            closed = false;
        }
        else if (TriggerEditTarget() is { } target)
        {
            outline = CurrentTriggerPoints(target);
            closed = true;
        }
        else
            return;

        EnsureHighlightBuffer();
        if (!_hasHighlightBuffer)
            return;

        const float lift = PolygonHeightOffset + 0.05f;
        Vector3 Lifted(Vector3 point)
        {
            var floor = scene != null ? AreaWalkmesh.GroundHeightAt(scene.Tiles, point.X, point.Y) : null;
            return new Vector3(point.X, point.Y, (floor ?? point.Z) + lift);
        }

        var lifted = outline.Select(Lifted).ToArray();
        _gl.Disable(global::Silk.NET.OpenGL.EnableCap.DepthTest);
        SetUniformBool("hasTexture", false);
        SetUniformBool("unlit", true);
        SetUniformFloat("alphaCutoff", 0f);
        SetUniformFloat("flatAlpha", 1f);
        SetUniformMatrix4("model", Matrix4x4.Identity);

        var segments = new List<Vector3>();
        var edgeCount = closed ? lifted.Length : lifted.Length - 1;
        for (var i = 0; i < edgeCount; i++)
        {
            segments.Add(lifted[i]);
            segments.Add(lifted[(i + 1) % lifted.Length]);
        }

        if (segments.Count > 0)
            DrawGizmoLines(BuildLineVertices(segments), TriggerEditOutlineColor);

        var size = Math.Clamp(_distance * 0.012f, 0.12f, 1.2f);
        var normal = new List<Vector3>();
        var hot = new List<Vector3>();
        var handleCount = _triggerDrawActive ? _triggerDrawPoints.Count : lifted.Length;
        for (var i = 0; i < handleCount; i++)
        {
            var bucket = i == _triggerDragVertex || i == _triggerHoverVertex && _dragMode != DragMode.TriggerVertex
                ? hot
                : normal;
            var p = lifted[i];
            bucket.Add(p - new Vector3(size, 0, 0)); bucket.Add(p + new Vector3(size, 0, 0));
            bucket.Add(p - new Vector3(0, size, 0)); bucket.Add(p + new Vector3(0, size, 0));
            bucket.Add(p - new Vector3(0, 0, size)); bucket.Add(p + new Vector3(0, 0, size));
        }

        if (normal.Count > 0)
            DrawGizmoLines(BuildLineVertices(normal), TriggerHandleColor);
        if (hot.Count > 0)
            DrawGizmoLines(BuildLineVertices(hot), TriggerHandleHotColor);

        _gl.Enable(global::Silk.NET.OpenGL.EnableCap.DepthTest);
    }
}
