using System.Numerics;

namespace Nwn.Toolset.Avalonia.Areas
{
    /// <summary>
    /// The orthographic light frustum for one shadow map: where the map points, how much ground
    /// it covers, and the numbers the receiving shader needs to bias against its own texels.
    /// </summary>
    /// <remarks>
    /// Pure maths, kept apart from the GL objects so the fit can be tested without a context. The
    /// fit is a tight rectangle around a world-space box (the part of the area the camera can see,
    /// clipped to the area's own footprint) as seen from the light, which is why a 32x32-tile area
    /// still gets usable resolution when the camera is zoomed in on a corner of it.
    /// </remarks>
    internal readonly record struct AreaShadowFit(
        Matrix4x4 LightViewProjection,
        float DepthRangeMetres,
        float WorldMetresPerTexel,
        Vector3 RegionMin,
        Vector3 RegionMax)
    {
        /// <summary>
        /// How far toward the light the depth range reaches past the region, so a tall caster
        /// standing outside the region can still shadow into it.
        /// </summary>
        public const float CasterReachMetres = 150f;

        /// <summary>Builds the light frustum around <paramref name="regionMin"/>..<paramref name="regionMax"/>.</summary>
        /// <param name="regionMin">Low corner of the world box to shadow.</param>
        /// <param name="regionMax">High corner of the world box to shadow.</param>
        /// <param name="towardLight">Direction from the scene toward the light (need not be normalised).</param>
        /// <param name="mapSize">Shadow map edge in texels.</param>
        public static AreaShadowFit Create(Vector3 regionMin, Vector3 regionMax, Vector3 towardLight, int mapSize)
        {
            var light = Vector3.Normalize(towardLight);
            var center = (regionMin + regionMax) * 0.5f;
            var up = MathF.Abs(light.Z) > 0.99f ? Vector3.UnitY : Vector3.UnitZ;
            var view = Matrix4x4.CreateLookAt(center + light, center, up);

            var minX = float.MaxValue;
            var minY = float.MaxValue;
            var minZ = float.MaxValue;
            var maxX = float.MinValue;
            var maxY = float.MinValue;
            var maxZ = float.MinValue;
            for (var corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? regionMin.X : regionMax.X,
                    (corner & 2) == 0 ? regionMin.Y : regionMax.Y,
                    (corner & 4) == 0 ? regionMin.Z : regionMax.Z);
                var lightSpace = Vector3.Transform(point, view);
                minX = MathF.Min(minX, lightSpace.X);
                maxX = MathF.Max(maxX, lightSpace.X);
                minY = MathF.Min(minY, lightSpace.Y);
                maxY = MathF.Max(maxY, lightSpace.Y);
                minZ = MathF.Min(minZ, lightSpace.Z);
                maxZ = MathF.Max(maxZ, lightSpace.Z);
            }

            // Square, so a texel is the same size both ways and the PCF kernel stays round.
            var side = MathF.Max(MathF.Max(maxX - minX, maxY - minY), 1f);
            var midX = (minX + maxX) * 0.5f;
            var midY = (minY + maxY) * 0.5f;

            // The light looks down -Z of its view space, so distance in front of it is -z.
            var near = -maxZ - CasterReachMetres;
            var far = -minZ + 1f;
            var projection = Matrix4x4.CreateOrthographicOffCenter(
                midX - side * 0.5f, midX + side * 0.5f,
                midY - side * 0.5f, midY + side * 0.5f,
                near, far);

            return new AreaShadowFit(view * projection, far - near, side / mapSize, regionMin, regionMax);
        }

        /// <summary>
        /// The ground region a camera needs shadowed: a box around the orbit target as wide as the
        /// view can reach, clipped to the area's footprint and height band.
        /// </summary>
        public static (Vector3 Min, Vector3 Max) VisibleRegion(
            Vector3 target, float reachMetres, Vector3 areaMin, Vector3 areaMax)
        {
            var min = Vector3.Max(areaMin, new Vector3(target.X - reachMetres, target.Y - reachMetres, areaMin.Z));
            var max = Vector3.Min(areaMax, new Vector3(target.X + reachMetres, target.Y + reachMetres, areaMax.Z));

            // A target outside the area (or a degenerate area) still needs a non-empty region.
            if (max.X <= min.X || max.Y <= min.Y)
                return (areaMin, areaMax);

            return (min, max);
        }

        /// <summary>
        /// Whether a map fitted for <paramref name="covered"/> can keep serving a camera that now
        /// needs <paramref name="needed"/>: the new region must lie inside the old one, and the old
        /// one must not be so much larger that the texels have become needlessly coarse.
        /// </summary>
        /// <remarks>
        /// The hysteresis is what keeps the pass off the per-frame path: orbiting leaves the region
        /// untouched, and panning only refits once the view walks out of the covered box.
        /// </remarks>
        public static bool CoversWithoutRefit(
            (Vector3 Min, Vector3 Max) covered, (Vector3 Min, Vector3 Max) needed, float maxCoarsening = 3f)
        {
            const float slack = 0.01f;
            var inside = needed.Min.X >= covered.Min.X - slack && needed.Min.Y >= covered.Min.Y - slack &&
                         needed.Max.X <= covered.Max.X + slack && needed.Max.Y <= covered.Max.Y + slack;
            if (!inside)
                return false;

            var coveredArea = (covered.Max.X - covered.Min.X) * (covered.Max.Y - covered.Min.Y);
            var neededArea = (needed.Max.X - needed.Min.X) * (needed.Max.Y - needed.Min.Y);
            return coveredArea <= neededArea * maxCoarsening * maxCoarsening;
        }

        /// <summary>
        /// True when a world box lies wholly outside the light's rectangle, so it can neither be
        /// lit nor cast into the covered region. Depth is not tested: casters toward the light are
        /// kept on purpose.
        /// </summary>
        public bool IsOutsideLightRectangle(Vector3 min, Vector3 max)
        {
            int left = 0, right = 0, bottom = 0, top = 0;
            for (var corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? min.X : max.X,
                    (corner & 2) == 0 ? min.Y : max.Y,
                    (corner & 4) == 0 ? min.Z : max.Z);
                var clip = Vector4.Transform(point, LightViewProjection);
                if (clip.X < -clip.W) left++;
                if (clip.X > clip.W) right++;
                if (clip.Y < -clip.W) bottom++;
                if (clip.Y > clip.W) top++;
            }

            return left == 8 || right == 8 || bottom == 8 || top == 8;
        }

        /// <summary>
        /// CPU twin of the receiver shader's lookup: where a world point lands in the map, as
        /// (u, v, depth) in 0..1, or null when it falls outside the rectangle. Used by tests to pin
        /// the depth convention the shader and the depth pass share.
        /// </summary>
        public Vector3? Project(Vector3 world)
        {
            var clip = Vector4.Transform(world, LightViewProjection);
            var ndc = new Vector3(clip.X, clip.Y, clip.Z) / clip.W;
            var result = new Vector3(ndc.X * 0.5f + 0.5f, ndc.Y * 0.5f + 0.5f, ndc.Z * 0.5f + 0.5f);
            return result.X is < 0f or > 1f || result.Y is < 0f or > 1f ? null : result;
        }
    }
}
