using Vector = Avalonia.Vector;
using System.Numerics;
using System.Reflection;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Nwn.Preview.Areas;
using Nwn.Toolset.Avalonia.Areas;
using Nwn.Toolset.Avalonia.Tests.Support;

namespace Nwn.Toolset.Avalonia.Tests.Areas;

[TestClass]
public sealed class AreaViewportVisibilityTests
{
    [TestMethod]
    public void WithoutKindsRemovesOnlyThoseKindsAndSharesTheTiles()
    {
        var creature = Marker(InstanceMarkerKind.Creature, 0);
        var placeable = Marker(InstanceMarkerKind.Placeable, 0);
        var scene = new AreaScene { Tileset = "t", Width = 2, Height = 2, Tiles = [], Instances = [creature, placeable], Diagnostics = new() };

        var filtered = AreaViewportControl.WithoutKinds(scene, new HashSet<InstanceMarkerKind> { InstanceMarkerKind.Creature });

        CollectionAssert.AreEqual(new[] { placeable }, filtered.Instances.ToArray());
        Assert.AreSame(scene.Tiles, filtered.Tiles);
        Assert.AreSame(scene, AreaViewportControl.WithoutKinds(scene, new HashSet<InstanceMarkerKind>()));
    }

    [TestMethod]
    public async Task HiddenKindsAreNotPickableByClickOrRectangleAndReturnWhenShown()
    {
        await GraphTestRuntime.RunAsync(CreateSurface, window =>
        {
            var viewport = ((AreaEditorSurface)window.Content!).Viewport;
            SetFrame(viewport);
            var marker = Marker(InstanceMarkerKind.Placeable, 0);
            viewport.Scene = viewport.Scene!.WithInstanceAdded(marker);
            var clicks = new List<InstanceMarker?>();
            AreaSelectionPick? rectangle = null;
            viewport.InstancePicked += hit => clicks.Add(hit);
            viewport.SelectionPicked += pick => rectangle = pick;
            var point = new Point(500, 325);

            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Assert.AreSame(marker, clicks.Last(), "Sanity: the marker is pickable while visible.");

            viewport.HiddenInstanceKinds = new HashSet<InstanceMarkerKind> { InstanceMarkerKind.Placeable };
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Assert.IsNull(clicks.Last(), "A hidden kind must not be picked.");

            window.MouseDown(new Point(400, 250), MouseButton.Left);
            window.MouseMove(new Point(600, 400));
            window.MouseUp(new Point(600, 400), MouseButton.Left);
            Assert.IsNotNull(rectangle);
            Assert.AreEqual(0, rectangle.Instances.Count, "A hidden kind must not be rectangle-selected.");
            Assert.AreSame(marker, viewport.Scene!.Instances.Single(), "Hiding never edits the scene itself.");

            viewport.HiddenInstanceKinds = new HashSet<InstanceMarkerKind>();
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Assert.AreSame(marker, clicks.Last());
        });
    }

    private static InstanceMarker Marker(InstanceMarkerKind kind, int index) => new()
    {
        Kind = kind, ListIndex = index, Position = new Vector3(10, 10, 0), Orientation = Vector2.UnitX
    };

    private static void SetFrame(AreaViewportControl viewport)
    {
        void Set(string name, object value) => typeof(AreaViewportControl)
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(viewport, value);
        Set("_viewportWidth", 1000); Set("_viewportHeight", 650);
        Set("_lastView", Matrix4x4.CreateLookAt(new Vector3(10, -20, 20), new Vector3(10, 10, 0), Vector3.UnitZ));
        Set("_lastProjection", Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4, 1000f / 650, 0.1f, 1000f));
    }

    private static AreaEditorSurface CreateSurface() => new()
    {
        Viewport =
        {
            Scene = new AreaScene { Tileset = "fixture_tile", Width = 2, Height = 2, Tiles = [], Instances = [], Diagnostics = new() },
        },
    };
}
