// SPDX-License-Identifier: MIT

using System.Numerics;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nwn.Preview.Areas;
using Nwn.Toolset.Avalonia.Areas;
using Nwn.Toolset.Avalonia.Tests.Support;
using Vector = Avalonia.Vector;

namespace Nwn.Toolset.Avalonia.Tests.Areas;

[TestClass]
public sealed class AreaViewportEditingTests
{
    private static readonly Matrix4x4 View =
        Matrix4x4.CreateLookAt(new Vector3(10, -20, 20), new Vector3(10, 10, 0), Vector3.UnitZ);
    private static readonly Matrix4x4 Projection =
        Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4, 1000f / 650, 0.1f, 1000f);

    [TestMethod]
    public async Task DraggingATriggerVertexPreviewsAndRaisesOneMovedEditOnRelease()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var (viewport, trigger) = SelectTrigger(window);
            var edits = new List<TriggerGeometryEdit>();
            viewport.TriggerGeometryEdited += edits.Add;

            var from = Screen(trigger.Geometry![0]);
            var to = Screen(new Vector3(6, 6, 0));
            window.MouseDown(from, MouseButton.Left);
            window.MouseMove(Midpoint(from, to), RawInputModifiers.LeftMouseButton);
            Assert.IsEmpty(edits, "Nothing is committed while the vertex is still being dragged.");
            window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            window.MouseUp(to, MouseButton.Left);

            Assert.HasCount(1, edits);
            Assert.AreEqual(TriggerGeometryEditKind.VertexMoved, edits[0].Kind);
            Assert.AreSame(trigger, edits[0].Instance);
            Assert.HasCount(4, edits[0].LocalPoints);
            // The trigger sits at (10, 10): a vertex dropped on world (6, 6) is (-4, -4) from it.
            Assert.AreEqual(-4f, edits[0].LocalPoints[0].X, 0.1f);
            Assert.AreEqual(-4f, edits[0].LocalPoints[0].Y, 0.1f);
            Assert.AreEqual(1f, edits[0].LocalPoints[1].X, 0.001f, "Untouched vertices keep their place.");
        });
    }

    [TestMethod]
    public async Task CtrlSnapsADraggedVertexToTheGridAndEscapeCancelsTheDrag()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var (viewport, trigger) = SelectTrigger(window);
            var edits = new List<TriggerGeometryEdit>();
            viewport.TriggerGeometryEdited += edits.Add;

            var from = Screen(trigger.Geometry![1]);
            var to = Screen(new Vector3(13.13f, 7.2f, 0));
            window.MouseDown(from, MouseButton.Left);
            window.MouseMove(to, RawInputModifiers.LeftMouseButton | RawInputModifiers.Control);
            window.MouseUp(to, MouseButton.Left, RawInputModifiers.Control);
            Assert.HasCount(1, edits);
            var moved = edits[0].LocalPoints[1] + trigger.Position;
            Assert.AreEqual(MathF.Round(moved.X / 0.5f) * 0.5f, moved.X, 0.001f);
            Assert.AreEqual(MathF.Round(moved.Y / 0.5f) * 0.5f, moved.Y, 0.001f);

            viewport.Scene = viewport.Scene; // the host rebuilt the scene
            (viewport, trigger) = SelectTrigger(window);
            edits.Clear();
            window.MouseDown(from, MouseButton.Left);
            window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            window.KeyPress(Key.Escape, RawInputModifiers.LeftMouseButton, PhysicalKey.None, null);
            window.MouseUp(to, MouseButton.Left);
            Assert.IsEmpty(edits);
        });
    }

    [TestMethod]
    public async Task DoubleClickingAnEdgeInsertsAVertexOnThatEdge()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var (viewport, trigger) = SelectTrigger(window);
            var edits = new List<TriggerGeometryEdit>();
            viewport.TriggerGeometryEdited += edits.Add;
            var middle = Screen(new Vector3(10, 9, 0)); // midpoint of the edge from (9,9) to (11,9)

            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);
            Assert.IsEmpty(edits, "A single click on the outline is not an insert.");
            window.MouseDown(middle, MouseButton.Left);
            window.MouseUp(middle, MouseButton.Left);

            Assert.HasCount(1, edits);
            Assert.AreEqual(TriggerGeometryEditKind.VertexInserted, edits[0].Kind);
            Assert.HasCount(5, edits[0].LocalPoints);
            Assert.AreEqual(0f, edits[0].LocalPoints[1].X, 0.05f);
            Assert.AreEqual(-1f, edits[0].LocalPoints[1].Y, 0.05f);
        });
    }

    [TestMethod]
    public async Task RightClickOrDeleteRemovesAVertexButNeverBelowThree()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var (viewport, trigger) = SelectTrigger(window);
            var edits = new List<TriggerGeometryEdit>();
            viewport.TriggerGeometryEdited += edits.Add;

            var corner = Screen(trigger.Geometry![2]);
            window.MouseDown(corner, MouseButton.Right);
            window.MouseUp(corner, MouseButton.Right);
            Assert.HasCount(1, edits);
            Assert.AreEqual(TriggerGeometryEditKind.VertexRemoved, edits[0].Kind);
            Assert.HasCount(3, edits[0].LocalPoints);

            // The host has not rebuilt yet, so the viewport still shows the three-point preview.
            var remaining = Screen(trigger.Geometry![0]);
            window.MouseMove(remaining);
            window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.None, null);
            window.KeyRelease(Key.Delete, RawInputModifiers.None, PhysicalKey.None, null);
            Assert.HasCount(1, edits, "A triangle cannot lose another vertex.");
        });
    }

    [TestMethod]
    public async Task DrawModeCollectsGroundPointsAndEnterFinishesWithAtLeastThree()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var viewport = ((AreaEditorSurface)window.Content!).Viewport;
            SetFrame(viewport);
            var drawn = new List<TriggerDrawResult>();
            viewport.TriggerPolygonDrawn += drawn.Add;
            viewport.BeginTriggerDraw("zone_blueprint");
            Assert.IsTrue(viewport.IsTriggerDrawActive);
            Assert.AreEqual(AreaViewportEditHint.DrawTrigger, viewport.EditHint);

            foreach (var point in new[] { new Vector3(6, 6, 0), new Vector3(14, 6, 0) })
            {
                window.MouseDown(Screen(point), MouseButton.Left);
                window.MouseUp(Screen(point), MouseButton.Left);
            }
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
            Assert.IsEmpty(drawn, "Two points are not a polygon.");

            foreach (var point in new[] { new Vector3(14, 14, 0), new Vector3(6, 14, 0) })
            {
                window.MouseDown(Screen(point), MouseButton.Left);
                window.MouseUp(Screen(point), MouseButton.Left);
            }
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);

            Assert.HasCount(1, drawn);
            Assert.AreEqual("zone_blueprint", drawn[0].Blueprint);
            Assert.HasCount(4, drawn[0].WorldPoints);
            Assert.AreEqual(6f, drawn[0].WorldPoints[0].X, 0.1f);
            Assert.IsFalse(viewport.IsTriggerDrawActive);
        });
    }

    [TestMethod]
    public async Task DrawModeFinishesOnDoubleClickAndEscapeCancels()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var viewport = ((AreaEditorSurface)window.Content!).Viewport;
            SetFrame(viewport);
            var drawn = new List<TriggerDrawResult>();
            var cancelled = 0;
            viewport.TriggerPolygonDrawn += drawn.Add;
            viewport.TriggerDrawCancelled += () => cancelled++;

            viewport.BeginTriggerDraw();
            foreach (var point in new[] { new Vector3(6, 6, 0), new Vector3(14, 6, 0), new Vector3(10, 14, 0) })
            {
                window.MouseDown(Screen(point), MouseButton.Left);
                window.MouseUp(Screen(point), MouseButton.Left);
            }
            var last = Screen(new Vector3(10, 14, 0));
            window.MouseDown(last, MouseButton.Left);
            window.MouseUp(last, MouseButton.Left);
            Assert.HasCount(1, drawn);
            Assert.HasCount(3, drawn[0].WorldPoints, "The double-click's repeat press adds no duplicate point.");

            viewport.BeginTriggerDraw();
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
            Assert.AreEqual(1, cancelled);
            Assert.IsFalse(viewport.IsTriggerDrawActive);
            Assert.HasCount(1, drawn);
        });
    }

    [TestMethod]
    public async Task CtrlWheelScalesTheSelectionByFivePercentPerNotchAndReportsOnceWhenCtrlIsReleased()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var viewport = ((AreaEditorSurface)window.Content!).Viewport;
            SetFrame(viewport);
            var crate = new InstanceMarker { Kind = InstanceMarkerKind.Placeable, ListIndex = 0,
                Position = new Vector3(10, 10, 0), Orientation = Vector2.UnitX,
                VisualTransform = Matrix4x4.CreateScale(2f) };
            viewport.Scene = viewport.Scene!.WithInstanceAdded(crate);
            viewport.SelectedInstance = crate;
            viewport.Focus();
            var readouts = new List<float?>();
            var scaled = new List<IReadOnlyList<InstanceScaleChange>>();
            viewport.ScalePreviewChanged += readouts.Add;
            viewport.SelectionScaled += scaled.Add;
            var before = viewport.CaptureViewportState()!.Value;

            var point = new Point(500, 325);
            window.MouseWheel(point, new Vector(0, 1), RawInputModifiers.Control);
            window.MouseWheel(point, new Vector(0, 1), RawInputModifiers.Control);
            Assert.IsEmpty(scaled, "The edit waits for the gesture to end.");
            Assert.AreEqual(2f * 1.05f * 1.05f, readouts[^1]!.Value, 0.001f);
            Assert.AreEqual(before.Distance, viewport.CaptureViewportState()!.Value.Distance, "Ctrl+wheel does not zoom.");

            window.KeyRelease(Key.LeftCtrl, RawInputModifiers.None, PhysicalKey.None, null);
            Assert.HasCount(1, scaled);
            Assert.AreSame(crate, scaled[0].Single().Instance);
            Assert.AreEqual(2f * 1.05f * 1.05f, scaled[0].Single().Scale, 0.001f);
            Assert.IsNull(readouts[^1]);

            window.MouseWheel(point, new Vector(0, 1), RawInputModifiers.None);
            Assert.AreNotEqual(before.Distance, viewport.CaptureViewportState()!.Value.Distance, "A plain wheel still zooms.");
        });
    }

    [TestMethod]
    public async Task CtrlWheelGestureAlsoEndsAfterTheLastNotchGoesQuiet()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var viewport = ((AreaEditorSurface)window.Content!).Viewport;
            SetFrame(viewport);
            var creature = new InstanceMarker { Kind = InstanceMarkerKind.Creature, ListIndex = 0,
                Position = new Vector3(10, 10, 0), Orientation = Vector2.UnitX };
            viewport.Scene = viewport.Scene!.WithInstanceAdded(creature);
            viewport.SelectedInstance = creature;
            var scaled = new List<IReadOnlyList<InstanceScaleChange>>();
            viewport.SelectionScaled += scaled.Add;

            window.MouseWheel(new Point(500, 325), new Vector(0, -1), RawInputModifiers.Control);
            Assert.IsEmpty(scaled);
            for (var waited = 0; waited < 20 && scaled.Count == 0; waited++)
            {
                Thread.Sleep(100);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.HasCount(1, scaled);
            Assert.AreEqual(1f / 1.05f, scaled[0].Single().Scale, 0.001f);
        });
    }

    [TestMethod]
    public async Task TheHintAndTheCameraPadNeverOverlapAtAnyWidth()
    {
        await GraphTestRuntime.RunAsync(() => new AreaSceneView(), window =>
        {
            var view = (AreaSceneView)window.Content!;
            view.Overlay = new() { HasSceneSelection = true, CanRotateSelection = true };
            foreach (var width in new[] { 330, 520, 700, 900, 1200 })
            {
                window.Width = width;
                Render(window);
                var hud = view.GetVisualDescendants().OfType<Border>()
                    .First(border => border.IsVisible && border.Background is global::Avalonia.Media.ISolidColorBrush &&
                                     border.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.StartsWith("Drag") == true));
                var pad = view.CameraControls.GetVisualAncestors().OfType<Border>().First();
                var hudBox = new Rect(hud.TranslatePoint(default, window)!.Value, hud.Bounds.Size);
                var padBox = new Rect(pad.TranslatePoint(default, window)!.Value, pad.Bounds.Size);
                Assert.IsFalse(hudBox.Intersects(padBox), $"HUD {hudBox} overlaps the pad {padBox} at width {width}.");
                Assert.IsTrue(hudBox.Right <= width + 0.5, $"HUD {hudBox} is clipped at width {width}.");
            }
        });
    }

    private static (AreaViewportControl Viewport, InstanceMarker Trigger) SelectTrigger(Window window)
    {
        var viewport = ((AreaEditorSurface)window.Content!).Viewport;
        SetFrame(viewport);
        var trigger = new InstanceMarker
        {
            Kind = InstanceMarkerKind.Trigger, ListIndex = 0, Position = new Vector3(10, 10, 0),
            Orientation = Vector2.UnitX,
            Geometry = [new Vector3(9, 9, 0), new Vector3(11, 9, 0), new Vector3(11, 11, 0), new Vector3(9, 11, 0)],
        };
        viewport.Scene = viewport.Scene!.WithInstanceAdded(trigger);
        viewport.SelectedInstance = trigger;
        Assert.AreEqual(AreaViewportEditHint.TriggerVertices, viewport.EditHint);
        return (viewport, trigger);
    }

    private static Point Screen(Vector3 world)
    {
        var clip = Vector4.Transform(new Vector4(world, 1), View * Projection);
        return new Point((clip.X / clip.W + 1) * 500, (1 - clip.Y / clip.W) * 325);
    }

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static void SetFrame(AreaViewportControl viewport)
    {
        void Set(string name, object value) => typeof(AreaViewportControl)
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(viewport, value);
        Set("_viewportWidth", 1000); Set("_viewportHeight", 650);
        Set("_lastView", View);
        Set("_lastProjection", Projection);
    }

    private static void Render(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        window.UpdateLayout();
    }

    private static AreaEditorSurface CreateSurface() => new()
    {
        Viewport =
        {
            Scene = new AreaScene
            {
                Tileset = "fixture_tile", Width = 2, Height = 2,
                Tiles = [], Instances = [], Diagnostics = new(),
            },
        },
    };
}
