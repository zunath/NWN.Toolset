using System.Numerics;
using Nwn.Preview.Areas;
using Nwn.Preview.Scene;
using Silk.NET.OpenGL;

namespace Nwn.Toolset.Avalonia.Areas;

public partial class AreaViewportControl
{
    /// <summary>
    /// Direction from the scene toward the light that casts shadows. The renderer models one fixed
    /// light for both day and night (<see cref="LightDir"/>, the same vector its diffuse term
    /// uses), so shadows fall exactly opposite to the shading rather than disagreeing with it.
    /// </summary>
    private static readonly Vector3 ShadowLightDirection = LightDir;

    /// <summary>
    /// Height band above the area's tile heights that casters can occupy, in metres. Tall props and
    /// tileset geometry must sit inside the fitted region or they cast nothing.
    /// </summary>
    private const float ShadowRegionTopMetres = 30f;

    private const float ShadowRegionBottomMetres = 3f;

    /// <summary>How far past the camera target, as a multiple of orbit distance, the view can see ground.</summary>
    private const float ShadowViewReach = 1.3f;

    /// <summary>Extra margin when refitting, so a small pan does not immediately need another refit.</summary>
    private const float ShadowRefitMargin = 1.25f;

    private readonly ShadowMapRenderer _shadowMap = new();
    private bool _showShadows;
    private AreaShadowFit? _shadowFit;
    private (Vector3 Min, Vector3 Max) _shadowCoveredRegion;
    private ShadowPassKey? _lastShadowPassKey;
    private bool _shadowsDrawnThisFrame;
    private int _shadowPassCount;
    private volatile bool _shadowsSupported;

    /// <summary>
    /// Whether to draw sun/moon shadows. Shadows still need the area itself to enable them for its
    /// current day/night state (the .are's SunShadows/MoonShadows) and a GL context able to render
    /// the depth pass; see <see cref="ShadowsSupported"/> and <see cref="ShadowsActive"/>.
    /// Off by default.
    /// </summary>
    public bool ShowShadows
    {
        get => _showShadows;
        set
        {
            if (_showShadows == value)
                return;

            _showShadows = value;
            RequestNextFrameRendering();
        }
    }

    /// <summary>
    /// True once the GL context has built the shadow pass. False before the first frame and on a
    /// context that cannot render depth textures, in which case the viewport draws without shadows.
    /// </summary>
    public bool ShadowsSupported => _shadowsSupported;

    /// <summary>True when the last completed frame actually drew with shadows applied.</summary>
    public bool ShadowsActive => Volatile.Read(ref _shadowsDrawnThisFrame);

    /// <summary>
    /// How many times the depth pass has run. It runs when the scene, light fit or camera region
    /// changes, not every frame; a host can watch this to confirm orbiting does not re-render it.
    /// </summary>
    public int ShadowPassCount => Volatile.Read(ref _shadowPassCount);

    private readonly record struct ShadowPassKey(
        long SceneVersion,
        bool HideCeilings,
        Matrix4x4 LightViewProjection,
        InstanceMarker? ManipulationPreview,
        Vector3 ManipulationPosition,
        long MaterialRevision,
        long MeshMetadataRevision,
        int ResolvedMaterials,
        long AnimationFrame,
        // The Ctrl+wheel scale preview: a new map per notch, compared by reference.
        object? ScalePreview);

    private void InitializeShadows(bool isOpenGles)
    {
        _shadowFit = null;
        _lastShadowPassKey = null;
        _shadowsSupported = _gl != null && _shadowMap.TryInitialize(_gl, isOpenGles);
    }

    private void DisposeShadows()
    {
        if (_gl != null)
            _shadowMap.Dispose(_gl);

        _shadowsSupported = false;
        _shadowFit = null;
        _lastShadowPassKey = null;
        Volatile.Write(ref _shadowsDrawnThisFrame, false);
    }

    /// <summary>Whether this area, in its current light, should be drawn with shadows at all.</summary>
    private bool ShadowsWanted(AreaScene scene) =>
        _showShadows &&
        _shadowMap.IsAvailable &&
        scene.Lighting.CastsShadows &&
        scene.Lighting.ShadowOpacity > 0f &&
        scene.Width > 0 &&
        scene.Height > 0 &&
        !IsSingleModelPreview(scene);

    /// <summary>
    /// Renders the depth map when something it depends on changed. Called once per frame, before
    /// the main pass; restores the framebuffer, viewport and colour mask it found.
    /// </summary>
    private void RenderShadowMapIfNeeded(AreaScene scene, float aspect)
    {
        Volatile.Write(ref _shadowsDrawnThisFrame, false);
        if (_gl == null || !ShadowsWanted(scene))
            return;

        try
        {
            var fit = FitShadowRegion(scene, aspect);
            var hideCeilings = HidesCeilings(scene);
            var idleElapsed = IdlePlaybackSeconds_Elapsed();
            var preview = PreviewAnimation();
            var animating = idleElapsed != null || preview.Running;
            var manipulated = _manipulationPreview;

            var key = new ShadowPassKey(
                Volatile.Read(ref _sceneState).Version,
                hideCeilings,
                fit.LightViewProjection,
                manipulated,
                manipulated?.Position ?? Vector3.Zero,
                _observedMaterialRevision,
                _observedMeshMetadataRevision,
                _rawTextureCache.Count,
                animating ? _frameStamp : 0,
                _scalePreview);

            if (_lastShadowPassKey != key)
            {
                RenderShadowPass(scene, fit, hideCeilings, idleElapsed, preview);
                // Counted after the pass: resolving materials inside it adds cache entries, and the
                // key must describe the cache the pass finished with or it would never settle.
                _lastShadowPassKey = key with { ResolvedMaterials = _rawTextureCache.Count };
                Interlocked.Increment(ref _shadowPassCount);
            }

            Volatile.Write(ref _shadowsDrawnThisFrame, true);
        }
        catch (Exception)
        {
            // A failed depth pass costs shadows, never the frame.
            _shadowFit = null;
            _lastShadowPassKey = null;
        }
    }

    private AreaShadowFit FitShadowRegion(AreaScene scene, float aspect)
    {
        var (areaMin, areaMax) = ShadowAreaBounds(scene);
        var reach = MathF.Max(_distance, 1f) * ShadowViewReach * MathF.Max(1f, aspect);
        var needed = AreaShadowFit.VisibleRegion(_target, reach, areaMin, areaMax);

        if (_shadowFit is { } existing &&
            _lastShadowPassKey is { } last &&
            last.SceneVersion == Volatile.Read(ref _sceneState).Version &&
            AreaShadowFit.CoversWithoutRefit(_shadowCoveredRegion, needed))
        {
            return existing;
        }

        _shadowCoveredRegion = AreaShadowFit.VisibleRegion(_target, reach * ShadowRefitMargin, areaMin, areaMax);
        var fit = AreaShadowFit.Create(
            _shadowCoveredRegion.Min, _shadowCoveredRegion.Max, ShadowLightDirection, ShadowMapRenderer.MapSize);
        _shadowFit = fit;
        return fit;
    }

    private static (Vector3 Min, Vector3 Max) ShadowAreaBounds(AreaScene scene)
    {
        var low = 0f;
        var high = 0f;
        foreach (var tile in scene.Tiles)
        {
            low = MathF.Min(low, tile.HeightOffset);
            high = MathF.Max(high, tile.HeightOffset);
        }

        return (
            new Vector3(0f, 0f, low - ShadowRegionBottomMetres),
            new Vector3(
                scene.Width * AreaSceneComposer.TileSize,
                scene.Height * AreaSceneComposer.TileSize,
                high + ShadowRegionTopMetres));
    }

    private void RenderShadowPass(
        AreaScene scene,
        AreaShadowFit fit,
        bool hideCeilings,
        float? idleElapsed,
        PreviewAnimationSnapshot preview)
    {
        var gl = _gl!;
        _shadowMap.Begin(gl, fit);
        try
        {
            DrawShadowTiles(fit, hideCeilings);
            DrawShadowInstances(scene, fit, idleElapsed, preview);
        }
        finally
        {
            gl.BindVertexArray(0);
            gl.ActiveTexture(TextureUnit.Texture0);
            _shadowMap.End(gl);
        }
    }

    private void DrawShadowTiles(AreaShadowFit fit, bool hideCeilings)
    {
        if (_tileBatches == null)
            return;

        var gl = _gl!;
        foreach (var batch in _tileBatches)
        {
            if (batch.Model == null)
            {
                DrawShadowFallbackCubes(fit, batch.Placements);
                continue;
            }

            var buffer = GetOrBuildModelBuffer(batch.Model);
            gl.BindVertexArray(buffer.Vao);
            foreach (var placement in batch.Placements)
            {
                if (PlacementOutsideLight(fit, placement))
                    continue;

                foreach (var meshRange in buffer.MeshRanges)
                {
                    if (hideCeilings && meshRange.TileFade != 0)
                        continue;
                    if (!PrepareShadowCaster(meshRange, batch.Model, null))
                        continue;

                    _shadowMap.SetModel(gl, meshRange.MeshTransform * placement.Transform);
                    DrawShadowElements(meshRange.IndexCount, meshRange.IndexOffset);
                }
            }
        }
    }

    private void DrawShadowFallbackCubes(AreaShadowFit fit, IReadOnlyList<TilePlacement> placements)
    {
        if (_fallbackCubeBuffer is not { } cube)
            return;

        var gl = _gl!;
        gl.BindVertexArray(cube.Vao);
        _shadowMap.SetCutout(gl, false, 0f);
        foreach (var placement in placements)
        {
            if (PlacementOutsideLight(fit, placement))
                continue;

            _shadowMap.SetModel(gl, placement.Transform);
            DrawShadowElements(cube.IndexCount, 0);
        }
    }

    private void DrawShadowInstances(
        AreaScene scene,
        AreaShadowFit fit,
        float? idleElapsed,
        PreviewAnimationSnapshot preview)
    {
        var gl = _gl!;
        foreach (var raw in scene.Instances)
        {
            // The same set the main pass draws as models; markers, emitters and the invisible
            // door/placeable geometry cast nothing.
            if (!DrawsAsModel(raw) || raw.Model?.IsInvisiblePlaceableGeometry == true || !CastsShadowForKind(raw))
                continue;

            var instance = Displayed(raw);
            if (AreaPicking.ComputeModelWorldBounds(instance) is { } bounds &&
                fit.IsOutsideLightRectangle(bounds.Min, bounds.Max))
            {
                continue;
            }

            var instanceTransform = AreaPicking.ComputeInstanceTransform(instance);
            var buffer = GetOrBuildModelBuffer(raw.Model!);
            gl.BindVertexArray(buffer.Vao);
            foreach (var meshRange in buffer.MeshRanges)
            {
                if (!PrepareShadowCaster(meshRange, raw.Model!, instance))
                    continue;

                _shadowMap.SetModel(
                    gl,
                    PreviewMeshTransform(meshRange, buffer, preview, idleElapsed) * instanceTransform);
                DrawShadowElements(
                    meshRange.IndexCount,
                    PreviewMeshIndexOffset(meshRange, buffer, preview, idleElapsed));
            }
        }
    }

    /// <summary>
    /// Whether an instance of this kind is drawn at all, and so may cast. The pass is normally given
    /// the scene already filtered by <see cref="HiddenInstanceKinds"/>; this keeps a hidden kind from
    /// leaving a shadow behind even if a caller passes the unfiltered scene.
    /// </summary>
    private bool CastsShadowForKind(InstanceMarker instance) => !_hiddenInstanceKinds.Contains(instance.Kind);

    /// <summary>
    /// Decides whether one mesh casts, and sets up the depth program for it. Skips meshes the MDL
    /// marks <c>shadow 0</c> and translucent or additive surfaces; alpha-cutout surfaces are drawn
    /// with their cutout so foliage casts the leaf and not its quad.
    /// </summary>
    private bool PrepareShadowCaster(MeshRange meshRange, RenderModel model, InstanceMarker? instance)
    {
        if (!meshRange.Mesh.CastsShadow)
            return false;

        var material = ResolveTexture(CreateMaterialRequest(
            meshRange.TextureName, meshRange.MaterialName, model, meshRange, instance));
        if (material.Blending == AreaViewportBlendMode.Additive || material.UseTextureAlpha)
            return false;

        var gl = _gl!;
        if (material.TexId != 0 && material.AlphaCutoff > 0f)
        {
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, material.TexId);
            _shadowMap.SetCutout(gl, true, material.AlphaCutoff);
        }
        else
        {
            _shadowMap.SetCutout(gl, false, 0f);
        }

        return true;
    }

    private unsafe void DrawShadowElements(int indexCount, int indexOffset) =>
        _gl!.DrawElements(PrimitiveType.Triangles, (uint)indexCount, DrawElementsType.UnsignedInt, (void*)indexOffset);

    private static bool PlacementOutsideLight(AreaShadowFit fit, TilePlacement placement) =>
        fit.IsOutsideLightRectangle(
            new Vector3(
                placement.CenterX - TileCullFootprintHalf,
                placement.CenterY - TileCullFootprintHalf,
                placement.HeightOffset - TileCullFloorMargin),
            new Vector3(
                placement.CenterX + TileCullFootprintHalf,
                placement.CenterY + TileCullFootprintHalf,
                placement.HeightOffset + TileCullCeilingMargin));

    /// <summary>Sets the main shader's shadow uniforms and binds the map. Call with the main program in use.</summary>
    private void BindShadowUniforms(AreaScene scene)
    {
        var active = Volatile.Read(ref _shadowsDrawnThisFrame) && _shadowFit != null;
        SetUniformBool("shadowsEnabled", active);
        SetUniformInt("shadowMap", ShadowMapRenderer.TextureUnitIndex);
        if (!active)
        {
            SetUniformFloat("shadowStrength", 0f);
            return;
        }

        var fit = _shadowFit!.Value;
        SetUniformMatrix4("shadowMatrix", fit.LightViewProjection);
        SetUniformFloat("shadowStrength", scene.Lighting.ShadowOpacity);
        SetUniformFloat("shadowTexelWorld", fit.WorldMetresPerTexel);
        SetUniformFloat("shadowDepthPerMetre", 0.5f / MathF.Max(fit.DepthRangeMetres, 0.001f));
        SetUniformFloat("shadowMapSize", ShadowMapRenderer.MapSize);

        var gl = _gl!;
        gl.ActiveTexture(TextureUnit.Texture0 + ShadowMapRenderer.TextureUnitIndex);
        gl.BindTexture(TextureTarget.Texture2D, _shadowMap.DepthTexture);
        gl.ActiveTexture(TextureUnit.Texture0);
    }
}
