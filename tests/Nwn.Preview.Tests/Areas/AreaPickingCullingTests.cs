// SPDX-License-Identifier: MIT

using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nwn.Preview.Areas;
using Nwn.Preview.Scene;

namespace Nwn.Preview.Tests.Areas;

/// <summary>
/// Picking has to test what the area view draws. Placeables are drawn with back faces culled, so a
/// ray that only meets a model's inside surface is looking at open air, not at that model. Reported in
/// SWLOR's dan_centcolony: clicking open ground, or an NPC, selected the 35 m "Building, Naboo 02"
/// whose origin was 26 m away, because its interior walls were hit from outside the drawn faces.
/// </summary>
[TestClass]
public sealed class AreaPickingCullingTests
{
    // Centre of the reported building, a hollow box roughly the size of swc_bldg_b_nab02 (35 x 17 x 40 m).
    private static readonly Vector3 BuildingOrigin = new(90.1f, 1.015f, 10f);

    [TestMethod]
    public void RayFromInsideAPlaceableShellDoesNotHitItsBackFaces()
    {
        var building = Building(InstanceMarkerKind.Placeable);
        var scene = Scene(building);

        // A camera low inside the shell, looking out at open courtyard ground.
        var ray = new PickRay(BuildingOrigin + new Vector3(0, 0, 5), Vector3.Normalize(new Vector3(1, 0.1f, -0.1f)));

        Assert.IsNull(AreaPicking.PickClosestInstance(ray, scene, showPlaceableModels: true));
        Assert.IsNull(AreaPicking.PickInstance(ray, building, drawsAsModel: true));
    }

    [TestMethod]
    public void RayFromOutsideStillHitsThePlaceableFrontFace()
    {
        var building = Building(InstanceMarkerKind.Placeable);
        var scene = Scene(building);
        var ray = new PickRay(BuildingOrigin + new Vector3(-60, 0, 20), Vector3.Normalize(new Vector3(1, 0, -0.1f)));

        Assert.AreSame(building, AreaPicking.PickClosestInstance(ray, scene, showPlaceableModels: true));
    }

    [TestMethod]
    public void MirroredPlaceableFollowsTheFlippedWindingTheRendererDraws()
    {
        // A negative scale flips the winding in world space, and the renderer culls by world winding, so
        // a mirrored shell is drawn inside-out: its interior faces are the visible ones.
        var building = Building(InstanceMarkerKind.Placeable, Matrix4x4.CreateScale(-1, 1, 1));
        var scene = Scene(building);
        var inside = new PickRay(BuildingOrigin + new Vector3(0, 0, 5), Vector3.Normalize(new Vector3(1, 0.1f, -0.1f)));

        Assert.AreSame(building, AreaPicking.PickClosestInstance(inside, scene, showPlaceableModels: true));
    }

    [TestMethod]
    public void CreaturesStayTwoSidedBecauseTheyAreDrawnTwoSided()
    {
        var creature = Building(InstanceMarkerKind.Creature);
        var scene = Scene(creature);
        var ray = new PickRay(BuildingOrigin + new Vector3(0, 0, 5), Vector3.Normalize(new Vector3(1, 0.1f, -0.1f)));

        Assert.AreSame(creature, AreaPicking.PickClosestInstance(ray, scene, showPlaceableModels: true));
    }

    private static AreaScene Scene(InstanceMarker marker) => new()
    {
        Tileset = "fixture", Width = 1, Height = 1, Tiles = [], Instances = [marker], Diagnostics = new(),
    };

    private static InstanceMarker Building(InstanceMarkerKind kind, Matrix4x4? visualTransform = null) => new()
    {
        Kind = kind,
        Position = BuildingOrigin,
        Orientation = Vector2.UnitX,
        VisualTransform = visualTransform ?? Matrix4x4.Identity,
        Model = new RenderModel { Meshes = [OutwardFacingBox(35f, 17f, 40f)] },
    };

    /// <summary>A closed box centred on the origin whose triangles all wind counter-clockwise seen from outside.</summary>
    private static RenderMesh OutwardFacingBox(float sizeX, float sizeY, float sizeZ)
    {
        var h = new Vector3(sizeX, sizeY, sizeZ) / 2f;
        var corners = new[]
        {
            new Vector3(-h.X, -h.Y, -h.Z), new Vector3(h.X, -h.Y, -h.Z), new Vector3(h.X, h.Y, -h.Z), new Vector3(-h.X, h.Y, -h.Z),
            new Vector3(-h.X, -h.Y, h.Z), new Vector3(h.X, -h.Y, h.Z), new Vector3(h.X, h.Y, h.Z), new Vector3(-h.X, h.Y, h.Z),
        };
        var quads = new[]
        {
            new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, // bottom, top
            new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, // -Y, +Y
            new[] { 1, 2, 6, 5 }, new[] { 3, 0, 4, 7 }, // +X, -X
        };
        var indices = new List<int>();
        foreach (var quad in quads)
            indices.AddRange([quad[0], quad[1], quad[2], quad[0], quad[2], quad[3]]);

        return new RenderMesh
        {
            NodeName = "shell",
            TextureName = string.Empty,
            Positions = corners.SelectMany(c => new[] { c.X, c.Y, c.Z }).ToArray(),
            Normals = [],
            TexCoords = [],
            Indices = indices.ToArray(),
            Transform = Matrix4x4.Identity,
        };
    }
}
