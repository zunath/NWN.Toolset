// SPDX-License-Identifier: MIT

using Nwn.Preview.Areas;

namespace Nwn.Toolset.Avalonia.Areas;

public partial class AreaViewportControl
{
    private IReadOnlySet<InstanceMarkerKind> _hiddenInstanceKinds = new HashSet<InstanceMarkerKind>();
    private AreaScene? _visibilitySource;
    private AreaScene? _visibilityResult;

    /// <summary>
    /// Instance kinds the map hides, for example while a builder works on the tiles under a crowd of
    /// creatures. Hidden objects are neither drawn nor pickable; the document is untouched and the
    /// host owns whether this is remembered. Empty (the default) shows everything.
    /// </summary>
    public IReadOnlySet<InstanceMarkerKind> HiddenInstanceKinds
    {
        get => _hiddenInstanceKinds;
        set
        {
            var next = new HashSet<InstanceMarkerKind>(value ?? new HashSet<InstanceMarkerKind>());
            if (next.SetEquals(_hiddenInstanceKinds))
                return;
            _hiddenInstanceKinds = next;
            _visibilitySource = null;
            _visibilityResult = null;
            // Trigger outlines are built per scene version, so they need a rebuild too, and the
            // shadow map, which caches on the scene version, must drop the hidden kinds' shadows.
            _renderedSceneVersion = -1;
            _lastShadowPassKey = null;
            RequestNextFrameRendering();
        }
    }

    /// <summary>
    /// <paramref name="scene"/> without the hidden kinds. The result is cached per source scene so the
    /// renderer sees a stable object between frames, and the tile list is shared by reference.
    /// </summary>
    private AreaScene? VisibleScene(AreaScene? scene)
    {
        if (scene == null || _hiddenInstanceKinds.Count == 0)
            return scene;
        if (!ReferenceEquals(scene, _visibilitySource))
        {
            _visibilityResult = WithoutKinds(scene, _hiddenInstanceKinds);
            _visibilitySource = scene;
        }

        return _visibilityResult;
    }

    /// <summary>
    /// A copy of <paramref name="scene"/> with every instance of the given kinds removed. Tiles and
    /// every other area-wide input are shared, so the renderer keeps its tile batches.
    /// </summary>
    public static AreaScene WithoutKinds(AreaScene scene, IReadOnlySet<InstanceMarkerKind> hidden)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(hidden);
        if (hidden.Count == 0)
            return scene;
        return new AreaScene
        {
            Tileset = scene.Tileset,
            Width = scene.Width,
            Height = scene.Height,
            Tiles = scene.Tiles,
            Instances = scene.Instances.Where(instance => !hidden.Contains(instance.Kind)).ToArray(),
            Diagnostics = scene.Diagnostics,
            DoorAnchors = scene.DoorAnchors,
            IsInteriorTileset = scene.IsInteriorTileset,
            Lighting = scene.Lighting
        };
    }
}
